using System.Net.Http.Json;

namespace BG.BegunOk.Staff.Api.IntegrationTests.Clients;

/// <summary>
/// HTTP-вызовы контроллера Employees.
/// </summary>
public sealed class EmployeesClient(HttpClient client)
{
    private const string Route = "/api/staff/employees";

    public Task<HttpResponseMessage> GetAsync()
    {
        return client.GetAsync(Route);
    }

    public Task<HttpResponseMessage> CreateAsync(string email)
    {
        return client.PostAsJsonAsync(Route, new { email, password = "test-password-123" });
    }

    public Task<HttpResponseMessage> UpdatePermissionsAsync(Guid id)
    {
        return client.PutAsJsonAsync($"{Route}/{id}/permissions", new { permissions = new[] { "warehouse.manage" } });
    }

    public Task<HttpResponseMessage> UpdateStatusAsync(Guid id)
    {
        return client.PutAsJsonAsync($"{Route}/{id}/status", new { disabled = true });
    }
}
