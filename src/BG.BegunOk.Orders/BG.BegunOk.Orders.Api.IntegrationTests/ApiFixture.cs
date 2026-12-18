using BG.BegunOk.Orders.Api.IntegrationTests.DbApi;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace BG.BegunOk.Orders.Api.IntegrationTests;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17")
        .WithTmpfsMount("/pgdata")
        .WithEnvironment("PGDATA", "/pgdata/data")
        .Build();

    private ApiFactory? factory;
    private NpgsqlDataSource? dataSource;
    private readonly byte[] key = RandomNumberGenerator.GetBytes(32);
    public const string InternalKey = "integration-test-key";
    public Guid UserId { get; } = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await postgres.StartAsync();
        dataSource = NpgsqlDataSource.Create(postgres.GetConnectionString());
        await ApplyMigrationsAsync(dataSource);
        factory = new ApiFactory(postgres.GetConnectionString(), Convert.ToBase64String(key));
    }

    public OrdersDbApi GetDbApi()
    {
        var source = dataSource ?? throw new InvalidOperationException("The test database is not initialized.");
        return new OrdersDbApi(new DbContextOptionsBuilder<OrdersSeedContext>().UseNpgsql(source).Options);
    }

    public HttpClient CreateClient(string? accountType = null, string? permission = null)
    {
        var client = factory!.CreateClient();
        if (accountType is null)
            return client;

        var claims = new List<Claim> { new("sub", UserId.ToString()), new("account_type", accountType) };
        if (permission is not null)
            claims.Add(new Claim("permission", permission));
        var token = new JwtSecurityToken("BG.BegunOk.Auth", "BG.BegunOk.Orders.Api", claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }

    private async Task ApplyMigrationsAsync(NpgsqlDataSource dataSource)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "db");
        var changelog = XDocument.Load(Path.Combine(path, "changelog.xml"));
        var root = changelog.Root!;
        await using var connection = await dataSource.OpenConnectionAsync();
        foreach (var include in root.Elements(root.Name.Namespace + "include"))
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(path, include.Attribute("file")!.Value));
            await using var transaction = await connection.BeginTransactionAsync();
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
    }

    public async Task DisposeAsync()
    {
        if (factory is not null)
            await factory.DisposeAsync();

        if (dataSource is not null)
            await dataSource.DisposeAsync();

        await postgres.DisposeAsync();
    }
}
