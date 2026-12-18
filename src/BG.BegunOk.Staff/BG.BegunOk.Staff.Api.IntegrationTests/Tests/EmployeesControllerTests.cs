using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Staff.Api.IntegrationTests.Clients;
using Xunit;

namespace BG.BegunOk.Staff.Api.IntegrationTests.Tests;

/// <summary>
/// Позитивные HTTP-сценарии контроллера Employees.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class EmployeesControllerTests(ApiFixture fixture)
{
    /// <summary>
    /// Возвращает карточки сотрудников.
    /// </summary>
    [Fact]
    public async Task Get_ReturnsEmployeesTest()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new EmployeesClient(http);
        using var response = await api.GetAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty((await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray());
    }

    /// <summary>
    /// Создаёт карточку после ответа Auth.
    /// </summary>
    [Fact]
    public async Task Create_ImportsAccountTest()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new EmployeesClient(http);
        var email = $"{Guid.NewGuid():N}@example.test";
        using var response = await api.CreateAsync(email);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(email, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email").GetString());
    }

    /// <summary>
    /// Передаёт изменение прав в Auth.
    /// </summary>
    [Fact]
    public async Task UpdatePermissions_ReturnsNoContentTest()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new EmployeesClient(http);
        using var response = await api.UpdatePermissionsAsync(TestEmployeeAccounts.ExistingId);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    /// <summary>
    /// Сохраняет отключение карточки сотрудника.
    /// </summary>
    [Fact]
    public async Task UpdateStatus_DisablesCardTest()
    {
        using var http = fixture.CreateClient("employee", "staff.manage");
        var api = new EmployeesClient(http);
        var id = TestEmployeeAccounts.ExistingId;
        await fixture.Database.WithEmployee(id, "existing@example.test").SaveAsync();
        using var response = await api.UpdateStatusAsync(id);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var list = await api.GetAsync();
        var body = await list.Content.ReadFromJsonAsync<JsonElement>();
        var employee = Assert.Single(body.EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        Assert.True(employee.GetProperty("disabled").GetBoolean());
    }

}
