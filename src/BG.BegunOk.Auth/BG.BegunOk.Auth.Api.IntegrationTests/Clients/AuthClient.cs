using System.Net.Http.Json;

namespace BG.BegunOk.Auth.Api.IntegrationTests.Clients;

/// <summary>
/// HTTP-вызовы контроллера Auth.
/// </summary>
public sealed class AuthClient(HttpClient client)
{
    private const string Route = "/api/auth";

    public Task<HttpResponseMessage> RegisterAsync(string email, string password)
    {
        return client.PostAsJsonAsync(Route + "/register", new { email, password });
    }

    public Task<HttpResponseMessage> LoginAsync(string email, string password)
    {
        return client.PostAsJsonAsync(Route + "/login", new { email, password });
    }

    public Task<HttpResponseMessage> GetIdentityAsync()
    {
        return client.GetAsync(Route + "/me");
    }

    public Task<HttpResponseMessage> UpdateProfileAsync(string fullName)
    {
        return client.PutAsJsonAsync(Route + "/profile", new { fullName });
    }
}
