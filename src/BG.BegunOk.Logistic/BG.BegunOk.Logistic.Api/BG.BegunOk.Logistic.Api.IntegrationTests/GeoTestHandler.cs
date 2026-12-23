using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BG.BegunOk.Logistic.Api.IntegrationTests;

/// <summary>
/// Имитирует внутренний Geo API в тестах границы доступа логистики.
/// </summary>
public sealed class GeoTestHandler : HttpMessageHandler
{
    private readonly ConcurrentDictionary<Guid, JsonElement> positions = new();
    private readonly ConcurrentDictionary<(Guid Customer, Guid Order), string> destinations = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (!request.Headers.TryGetValues("X-Geo-Key", out var keys) || keys.SingleOrDefault() != ApiFixture.InternalKey)
            return new(HttpStatusCode.Unauthorized);

        var path = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (path.Length == 5 && path[2] == "couriers" && Guid.TryParse(path[3], out var courier))
        {
            if (request.Method == HttpMethod.Put)
                positions[courier] = await request.Content!.ReadFromJsonAsync<JsonElement>(ct);
            else if (request.Method == HttpMethod.Delete)
                positions.TryRemove(courier, out _);
            return new(HttpStatusCode.NoContent);
        }
        if (path.Length == 5 && path[2] == "destinations" && request.Method == HttpMethod.Put)
        {
            var key = (Guid.Parse(path[3]), Guid.Parse(path[4]));
            var point = await request.Content!.ReadAsStringAsync(ct);
            return new(destinations.GetOrAdd(key, point) == point ? HttpStatusCode.NoContent : HttpStatusCode.Conflict);
        }
        if (path.Length == 3 && path[2] == "warehouse" && request.Method == HttpMethod.Put)
            return new(HttpStatusCode.NoContent);
        if (path.Length == 3 && path[2] == "route" && request.Method == HttpMethod.Post)
        {
            var body = await request.Content!.ReadFromJsonAsync<JsonElement>(ct);
            var position = body.GetProperty("courierId");
            var point = position.ValueKind == JsonValueKind.String && positions.TryGetValue(position.GetGuid(), out var value)
                ? (JsonElement?)value : null;
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new { Courier = point }) };
        }
        return new(HttpStatusCode.NotFound);
    }
}
