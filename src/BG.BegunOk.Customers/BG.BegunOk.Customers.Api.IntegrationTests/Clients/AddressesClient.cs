using System.Net.Http.Json;

namespace BG.BegunOk.Customers.Api.IntegrationTests.Clients;

/// <summary>
/// HTTP-вызовы контроллера Addresses.
/// </summary>
public sealed class AddressesClient(HttpClient client)
{
    private const string Route = "/api/customers/addresses";

    public Task<HttpResponseMessage> GetAsync()
    {
        return client.GetAsync(Route);
    }

    public Task<HttpResponseMessage> CreateAsync(string address)
    {
        return client.PostAsJsonAsync(Route, new { address });
    }

    public Task<HttpResponseMessage> DeleteAsync(string address)
    {
        return client.DeleteAsync(Route + "?address=" + Uri.EscapeDataString(address));
    }
}
