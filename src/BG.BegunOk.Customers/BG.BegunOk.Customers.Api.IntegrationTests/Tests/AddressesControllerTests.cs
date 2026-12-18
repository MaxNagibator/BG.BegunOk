using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Customers.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Customers.Api.IntegrationTests.Tests;

/// <summary>
/// Позитивные HTTP-сценарии контроллера Addresses.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class AddressesControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Возвращает адрес покупателя.
    /// </summary>
    [Fact]
    public async Task Get_ReturnsSeededAddressTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new AddressesClient(http);
        var address = "Улица Садовая, 11";
        await fixture.Database.WithAddress(fixture.UserId, address).SaveAsync();
        using var response = await api.GetAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(address, (await response.Content.ReadFromJsonAsync<string[]>())!);
    }

    /// <summary>
    /// Сохраняет новый адрес доставки.
    /// </summary>
    [Fact]
    public async Task Create_SavesAddressTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new AddressesClient(http);
        var address = "Улица Садовая, 12";
        using var response = await api.CreateAsync(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(address, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("address").GetString());
    }

    /// <summary>
    /// Удаляет адрес покупателя.
    /// </summary>
    [Fact]
    public async Task Delete_RemovesAddressTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new AddressesClient(http);
        var address = "Улица Садовая, 13";
        await fixture.Database.WithAddress(fixture.UserId, address).SaveAsync();
        using var response = await api.DeleteAsync(address);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var list = await api.GetAsync();
        Assert.DoesNotContain(address, (await list.Content.ReadFromJsonAsync<string[]>())!);
    }
}
