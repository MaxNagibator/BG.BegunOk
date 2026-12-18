using System.Net.Http.Json;

namespace BG.BegunOk.Auth.Api.IntegrationTests.Clients;

/// <summary>
/// HTTP-вызовы контроллера Staff.
/// </summary>
public sealed class StaffClient(HttpClient client)
{
    private const string Route = "/internal/staff/employees";

    public Task<HttpResponseMessage> GetAsync()
    {
        return SendAsync(HttpMethod.Get, Route);
    }

    public Task<HttpResponseMessage> CreateAsync(string email)
    {
        return SendAsync(HttpMethod.Post, Route, new { email, password = "valid-test-password", permissions = new[] { "warehouse.manage" } });
    }

    public Task<HttpResponseMessage> UpdatePermissionsAsync(Guid id, string permission = "warehouse.manage")
    {
        return SendAsync(HttpMethod.Put, $"{Route}/{id}/permissions", new { permissions = new[] { permission } });
    }

    public Task<HttpResponseMessage> UpdateStatusAsync(Guid id)
    {
        return SendAsync(HttpMethod.Put, $"{Route}/{id}/status", new { disabled = true });
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-Staff-Key", ApiFixture.InternalKey);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }
}
