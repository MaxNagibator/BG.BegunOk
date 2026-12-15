using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace BG.BegunOk.Customers.Dal.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17")
        .WithTmpfsMount("/pgdata")
        .WithEnvironment("PGDATA", "/pgdata/data")
        .Build();

    private NpgsqlDataSource? dataSource;

    public AddressRepository Repository { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await postgres.StartAsync();
        dataSource = NpgsqlDataSource.Create(postgres.GetConnectionString());
        var directory = Path.Combine(AppContext.BaseDirectory, "migrations");
        foreach (var migration in Directory.GetFiles(directory, "*.sql").Order(StringComparer.Ordinal))
        {
            await using var command = dataSource.CreateCommand(await File.ReadAllTextAsync(migration));
            await command.ExecuteNonQueryAsync();
        }

        Repository = new AddressRepository(dataSource);
    }

    public async Task DisposeAsync()
    {
        if (dataSource is not null)
            await dataSource.DisposeAsync();
        await postgres.DisposeAsync();
    }
}
