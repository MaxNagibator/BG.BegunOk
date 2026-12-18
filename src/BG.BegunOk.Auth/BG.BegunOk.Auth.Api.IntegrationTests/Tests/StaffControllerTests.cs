using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Auth.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Auth.Api.IntegrationTests.Tests;

/// <summary>
/// Позитивные HTTP-сценарии контроллера Staff.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class StaffControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Возвращает учётные записи сотрудников.
    /// </summary>
    [Fact]
    public async Task Get_ReturnsEmployees()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new StaffClient(http);
        await fixture.Database.WithEmployee(out var id).SaveAsync();
        using var response = await api.GetAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains((await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
    }

    /// <summary>
    /// Создаёт учётную запись сотрудника.
    /// </summary>
    [Fact]
    public async Task Create_RegistersEmployee()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new StaffClient(http);
        using var response = await api.CreateAsync($"{Guid.NewGuid():N}@example.test");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    /// <summary>
    /// Сохраняет права сотрудника.
    /// </summary>
    [Fact]
    public async Task UpdatePermissions_SavesPermissions()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new StaffClient(http);
        await fixture.Database.WithEmployee(out var id).SaveAsync();
        using var response = await api.UpdatePermissionsAsync(id);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    /// <summary>
    /// Отключает учётную запись сотрудника.
    /// </summary>
    [Fact]
    public async Task UpdateStatus_DisablesEmployee()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new StaffClient(http);
        await fixture.Database.WithEmployee(out var id).SaveAsync();
        using var response = await api.UpdateStatusAsync(id);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
