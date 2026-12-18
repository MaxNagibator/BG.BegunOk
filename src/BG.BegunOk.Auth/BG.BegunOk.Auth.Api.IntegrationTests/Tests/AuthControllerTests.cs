using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Auth.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Auth.Api.IntegrationTests.Tests;

/// <summary>
/// Позитивные HTTP-сценарии контроллера Auth.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class AuthControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Регистрирует покупателя и выдаёт токен.
    /// </summary>
    [Fact]
    public async Task Register_ReturnsTokenTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new AuthClient(http);
        using var response = await api.RegisterAsync($"{Guid.NewGuid():N}@example.test", "valid-test-password");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(string.IsNullOrEmpty((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()));
    }

    /// <summary>
    /// Выполняет вход с действующим паролем.
    /// </summary>
    [Fact]
    public async Task Login_ReturnsTokenTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new AuthClient(http);
        var email = $"{Guid.NewGuid():N}@example.test";
        await fixture.Database.WithCustomer(Guid.NewGuid(), email).SaveAsync();
        using var response = await api.LoginAsync(email, "valid-test-password");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(string.IsNullOrEmpty((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()));
    }

    /// <summary>
    /// Возвращает данные текущего покупателя.
    /// </summary>
    [Fact]
    public async Task GetIdentity_ReturnsAccountTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new AuthClient(http);
        await fixture.Database.WithCustomer(fixture.UserId, "identity@example.test").SaveAsync();
        using var response = await api.GetIdentityAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("identity@example.test", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email").GetString());
    }

    /// <summary>
    /// Обновляет имя текущего покупателя.
    /// </summary>
    [Fact]
    public async Task UpdateProfile_SavesNameTest()
    {
        using var http = fixture.CreateClient("customer");
        var api = new AuthClient(http);
        await fixture.Database.WithCustomer(fixture.UserId, "identity@example.test").SaveAsync();
        using var response = await api.UpdateProfileAsync("Тестовый Покупатель");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Тестовый Покупатель", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("fullName").GetString());
    }
}
