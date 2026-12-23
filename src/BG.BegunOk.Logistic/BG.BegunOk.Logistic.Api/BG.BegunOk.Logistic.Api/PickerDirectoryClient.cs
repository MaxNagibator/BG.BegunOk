namespace BG.BegunOk.Logistic.Api;

/// <summary>
/// Получает действующих сборщиков для первичного назначения заказа.
/// </summary>
public sealed class PickerDirectoryClient(IHttpClientFactory clients, IConfiguration configuration)
{
    public async Task<Guid?> FindPickerAsync(CancellationToken ct)
    {
        var key = configuration["Logistic:DirectoryKey"];
        if (string.IsNullOrWhiteSpace(key))
            return null;

        try
        {
            using var client = clients.CreateClient("auth");
            using var request = new HttpRequestMessage(HttpMethod.Get, "/internal/logistics/pickers");
            request.Headers.Add("X-Logistic-Directory-Key", key);
            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return null;

            var pickerIds = await response.Content.ReadFromJsonAsync<Guid[]>(ct);
            return pickerIds is { Length: > 0 } ? pickerIds[Random.Shared.Next(pickerIds.Length)] : null;
        }
        catch (Exception error) when (!ct.IsCancellationRequested &&
            error is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
