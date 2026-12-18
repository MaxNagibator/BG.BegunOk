using Npgsql;

namespace BG.BegunOk.Auth.Api.IntegrationTests;

public sealed class TestDatabaseClient(NpgsqlDataSource dataSource)
{
    internal async Task ExecuteAsync(string sql, params object[] values)
    {
        await using var command = dataSource.CreateCommand(sql);
        foreach (var value in values)
            command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync();
    }

    public TestDatabaseSeed WithCustomer(Guid id, string email)
    {
        var hash = new Microsoft.AspNetCore.Identity.PasswordHasher<object>().HashPassword(new object(), "valid-test-password");
        return new TestDatabaseSeed(this, """
            INSERT INTO public.users (id, email, normalized_email, password_hash, account_type)
            VALUES ($1, $2, $3, $4, 'customer') ON CONFLICT (id) DO NOTHING
            """, id, email, email.ToUpperInvariant(), hash);
    }

    public TestDatabaseSeed WithEmployee(out Guid id)
    {
        id = Guid.NewGuid();
        var email = $"{id:N}@example.test";
        return new TestDatabaseSeed(this, """
            INSERT INTO public.users (id, email, normalized_email, password_hash, account_type)
            VALUES ($1, $2, $3, 'test', 'employee')
            """, id, email, email.ToUpperInvariant());
    }
}
