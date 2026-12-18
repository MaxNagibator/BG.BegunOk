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
    public async Task Get_ReturnsEmployeesTest()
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
    public async Task Create_RegistersEmployeeTest()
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
    public async Task UpdatePermissions_SavesPermissionsTest()
    {
        // Arrange
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new StaffClient(http);
        await fixture.Database.WithEmployee(out var id).SaveAsync();

        // Act
        using var response = await api.UpdatePermissionsAsync(id, "orders.catalog.manage");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var list = await api.GetAsync();
        var employee = Assert.Single((await list.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == id);
        Assert.Contains(employee.GetProperty("permissions").EnumerateArray(),
            permission => permission.GetString() == "orders.catalog.manage");
    }

    /// <summary>
    /// Отключает учётную запись сотрудника.
    /// </summary>
    [Fact]
    public async Task UpdateStatus_DisablesEmployeeTest()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new StaffClient(http);
        await fixture.Database.WithEmployee(out var id).SaveAsync();
        using var response = await api.UpdateStatusAsync(id);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
