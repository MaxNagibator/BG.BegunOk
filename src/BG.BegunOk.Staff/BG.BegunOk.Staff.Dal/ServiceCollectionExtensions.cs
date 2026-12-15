using BG.BegunOk.Staff.Bll;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BG.BegunOk.Staff.Dal;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStaffData(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Staff")
            ?? throw new InvalidOperationException("Set ConnectionStrings__Staff.");
        var authKey = configuration["Staff:AuthKey"]
            ?? throw new InvalidOperationException("Set Staff__AuthKey.");

        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddHttpClient<IEmployeeAccounts, AuthEmployeeAccounts>(client =>
        {
            client.BaseAddress = new Uri(configuration["Staff:AuthUrl"] ?? "http://127.0.0.1:5101");
            client.DefaultRequestHeaders.Add("X-Staff-Key", authKey);
            client.Timeout = TimeSpan.FromSeconds(5);
        });
        services.AddSingleton<IEmployeeRepository, PostgresEmployeeRepository>();
        return services;
    }
}
