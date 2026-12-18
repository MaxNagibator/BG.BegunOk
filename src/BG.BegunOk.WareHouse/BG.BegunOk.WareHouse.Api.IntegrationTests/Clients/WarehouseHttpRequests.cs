using System.Net.Http.Json;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients;

/// <summary>
/// Отправляет запросы тестового клиента с идентификатором корреляции.
/// </summary>
public static class WarehouseHttpRequests
{
    /// <summary>
    /// Добавляет заголовок к конкретному запросу и отправляет его.
    /// </summary>
    public static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path,
        string? correlationId, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (correlationId is not null)
            request.Headers.Add(RequestLoggingMiddleware.CorrelationHeader, correlationId);

        return await client.SendAsync(request);
    }

    /// <summary>
    /// Читает JSON из успешного ответа API.
    /// </summary>
    public static async Task<T?> GetJsonAsync<T>(HttpClient client, string path, string? correlationId)
    {
        using var response = await SendAsync(client, HttpMethod.Get, path, correlationId);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>();
    }

    /// <summary>
    /// Читает текст из успешного ответа API.
    /// </summary>
    public static async Task<string> GetStringAsync(HttpClient client, string path, string? correlationId)
    {
        using var response = await SendAsync(client, HttpMethod.Get, path, correlationId);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }
}
