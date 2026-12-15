using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BG.BegunOk.Staff.Bll;

namespace BG.BegunOk.Staff.Dal;

public sealed class AuthEmployeeAccounts(HttpClient client) : IEmployeeAccounts
{
    public async Task<(AuthResult Result, Employee[] Accounts)> ListAsync(string authorization, CancellationToken ct)
    {
        using var response = await SendAsync(authorization, HttpMethod.Get, "", null, ct);
        if (!response.IsSuccessStatusCode)
            return (await ReadResultAsync(response, ct), []);

        var accounts = await response.Content.ReadFromJsonAsync<Employee[]>(cancellationToken: ct) ?? [];
        return (new AuthResult((int)response.StatusCode), accounts);
    }

    public async Task<(AuthResult Result, Employee? Account)> CreateAsync(string authorization, JsonElement body, CancellationToken ct)
    {
        using var response = await SendAsync(authorization, HttpMethod.Post, "", body, ct);
        if (response.StatusCode != HttpStatusCode.Created)
            return (await ReadResultAsync(response, ct), null);

        var account = await response.Content.ReadFromJsonAsync<Employee>(cancellationToken: ct);
        return (new AuthResult(201), account);
    }

    public async Task<AuthResult> SetPermissionsAsync(string authorization, Guid id, JsonElement body, CancellationToken ct)
    {
        using var response = await SendAsync(authorization, HttpMethod.Put, $"/{id}/permissions", body, ct);
        return await ReadResultAsync(response, ct);
    }

    public async Task<AuthResult> SetStatusAsync(string authorization, Guid id, EmployeeStatus status, CancellationToken ct)
    {
        using var response = await SendAsync(authorization, HttpMethod.Put, $"/{id}/status", status, ct);
        return await ReadResultAsync(response, ct);
    }

    private static async Task<AuthResult> ReadResultAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;
        return new AuthResult(status, status < 500 ? await response.Content.ReadAsStringAsync(ct) : "");
    }

    private async Task<HttpResponseMessage> SendAsync(string authorization,
        HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, "/internal/staff/employees" + path);
        request.Headers.TryAddWithoutValidation("Authorization", authorization);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        try
        {
            return await client.SendAsync(request, ct);
        }
        catch (HttpRequestException)
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }
    }
}
