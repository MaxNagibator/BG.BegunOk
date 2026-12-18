namespace BG.BegunOk.Customers.Api.IntegrationTests;

/// <summary>
/// Подготовленная запись, которая создаётся при вызове SaveAsync.
/// </summary>
public sealed class TestDatabaseSeed(TestDatabaseClient database, string sql, params object[] values)
{
    public Task SaveAsync()
    {
        return database.ExecuteAsync(sql, values);
    }
}
