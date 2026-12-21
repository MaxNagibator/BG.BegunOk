using BG.BegunOk.Auth.Business.Services;
using BG.BegunOk.Auth.Business;

namespace BG.BegunOk.Auth.Api;

internal static class EmployeeProvisioning
{
    public static async Task<int> RunAsync(string[] args, IConfiguration configuration, AccountService accounts)
    {
        if (args is ["create-local-admin"])
        {
            var created = await accounts.CreateLocalAdminAsync(CancellationToken.None);
            Console.WriteLine(created ? "Local admin created." : "Admin login already exists.");
            return created ? 0 : 1;
        }

        if (args is ["create-employee", var email, .. var permissions])
        {
            var password = configuration["Auth:EmployeePassword"];
            var result = await accounts.CreateEmployeeAsync(email, password, permissions, CancellationToken.None);
            if (result.Account is not null)
            {
                Console.WriteLine("Employee account created.");
                return 0;
            }

            if (result.Error == AccountCreationError.EmailTaken)
            {
                Console.Error.WriteLine("An account with this email already exists.");
                return 1;
            }
        }

        Console.Error.WriteLine("Usage: create-employee <email> [orders.manage] [orders.catalog.manage] [warehouse.manage] [logistic.manage] [logistic.courier] [logistic.picker]. Set Auth__EmployeePassword.");
        return 2;
    }
}
