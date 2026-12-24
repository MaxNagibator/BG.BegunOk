using System.Text.Json;
using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api;

/// <summary>
/// Вызывает внутренний Geo API после проверки прав в логистике.
/// </summary>
public sealed class GeoClient(HttpClient client, IConfiguration configuration)
{
    public Task<IResult> SavePositionAsync(Guid courier, MapPoint point, CancellationToken ct, bool manual = false)
    {
        return SendAsync(HttpMethod.Put, $"internal/geo/couriers/{courier}/position" + (manual ? "?manual=true" : ""), point, ct);
    }

    public Task<IResult> DeletePositionAsync(Guid courier, CancellationToken ct)
    {
        return SendAsync(HttpMethod.Delete, $"internal/geo/couriers/{courier}/position", null, ct);
    }

    public Task<IResult> RouteAsync(Guid customer, Guid order, TrackingOrder delivery, CancellationToken ct, bool customerView = false, bool summaryOnly = false)
    {
        return SendAsync(HttpMethod.Post, "internal/geo/route",
            new { CustomerId = customer, OrderId = order, delivery.Address, delivery.CourierId, delivery.PickedUp, CustomerView = customerView, SummaryOnly = summaryOnly }, ct);
    }

    public Task<IResult> RegisterDestinationAsync(Guid customer, Guid order, MapPoint point, CancellationToken ct)
    {
        return SendAsync(HttpMethod.Put, $"internal/geo/destinations/{customer}/{order}", point, ct);
    }

    public Task<IResult> SearchAddressesAsync(string query, CancellationToken ct)
    {
        return SendAsync(HttpMethod.Get, "internal/geo/addresses?q=" + Uri.EscapeDataString(query), null, ct);
    }

    public Task<IResult> GetWarehouseAsync(CancellationToken ct)
    {
        return SendAsync(HttpMethod.Get, "internal/geo/warehouse", null, ct);
    }

    public Task<IResult> SaveWarehouseAsync(object warehouse, CancellationToken ct)
    {
        return SendAsync(HttpMethod.Put, "internal/geo/warehouse", warehouse, ct);
    }

    private async Task<IResult> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var key = configuration["Geo:InternalKey"];
        if (string.IsNullOrWhiteSpace(key))
            return Results.StatusCode(503);

        try
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add("X-Geo-Key", key);
            if (body is not null)
                request.Content = JsonContent.Create(body);
            using var response = await client.SendAsync(request, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
                return Results.NoContent();
            if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                return Results.Conflict(new { message = "Для заказа уже выбрана другая точка." });
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                return Results.BadRequest(new { message = "Проверьте название и координаты." });
            if (response.IsSuccessStatusCode)
                return Results.Json(await response.Content.ReadFromJsonAsync<JsonElement>(ct));
        }
        catch (Exception error) when (!ct.IsCancellationRequested &&
            error is HttpRequestException or OperationCanceledException or JsonException)
        {
            return Results.StatusCode(503);
        }
        return Results.StatusCode(503);
    }
}
