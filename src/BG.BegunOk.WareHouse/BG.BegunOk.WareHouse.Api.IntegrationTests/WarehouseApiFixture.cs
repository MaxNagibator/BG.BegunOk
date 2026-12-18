using Microsoft.EntityFrameworkCore;
using BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi;
using BG.BegunOk.WareHouse.Api.IntegrationTests.Clients;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests;

public sealed class WarehouseApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17")
        .WithTmpfsMount("/pgdata")
        .WithEnvironment("PGDATA", "/pgdata/data")
        .Build();

    private WarehouseApiFactory? factory;
    private NpgsqlDataSource? dataSource;
    public RequestLogProvider Logs { get; } = new();
    public WarehouseApiClient Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await postgres.StartAsync();
        dataSource = NpgsqlDataSource.Create(postgres.GetConnectionString());
        await ApplyMigrationsAsync(dataSource);

        var key = RandomNumberGenerator.GetBytes(32);
        factory = new WarehouseApiFactory(postgres.GetConnectionString(), Convert.ToBase64String(key), Logs);
        var client = factory.CreateClient();
        var token = new JwtSecurityToken(
            issuer: "BG.BegunOk.Auth",
            audience: "BG.BegunOk.Orders.Api",
            claims: [new Claim("sub", "warehouse-test-user"), new Claim("account_type", "employee"), new Claim("permission", "warehouse.manage")],
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        Api = new WarehouseApiClient(client);
    }

    /// <summary>
    /// Создаёт отдельный набор данных для сценария.
    /// </summary>
    public WarehouseDataSeed GetDbApi()
    {
        var source = dataSource ?? throw new InvalidOperationException("The test database is not initialized.");
        var options = new DbContextOptionsBuilder<WarehouseSeedContext>().UseNpgsql(source).Options;
        return new WarehouseDataSeed(options);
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
