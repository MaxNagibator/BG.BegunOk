using BG.BegunOk.Logistic.Geo.Api.Models;
using BG.BegunOk.Logistic.Geo.Api.Dto;

using System.Text.Json;

namespace BG.BegunOk.Logistic.Geo.Api.Clients;

/// <summary>
/// Геокодирует адреса и прокладывает пешие маршруты через openrouteservice.
/// </summary>
public sealed class RouteProvider(HttpClient client, IConfiguration configuration)
{
    private string? Key => configuration["Maps:ApiKey"];

    public async Task<JsonElement?> SearchAddressesAsync(string query, CancellationToken ct)
    {
        if (!Uri.TryCreate(configuration["Maps:TrackBuilderUrl"], UriKind.Absolute, out var address))
            return null;

        var target = new Uri(address, "addresses?q=" + Uri.EscapeDataString(query));
        using var request = new HttpRequestMessage(HttpMethod.Get, target);
        using var json = await SendAsync(request, ct);
        return json?.RootElement.Clone();
    }

    public async Task<MapPoint?> GeocodeAsync(string address, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Key))
            return null;

        var locality = configuration["Maps:Locality"];
        var text = string.IsNullOrWhiteSpace(locality) ? address : $"{address}, {locality}";
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"geocode/search?layers=address&size=1&text={Uri.EscapeDataString(text)}&api_key={Uri.EscapeDataString(Key)}");
        using var json = await SendAsync(request, ct);
        if (json is null)
            return null;

        var features = json.RootElement.GetProperty("features");
        if (features.GetArrayLength() == 0)
            return null;

        var feature = features[0];
        var properties = feature.GetProperty("properties");
        if (!properties.TryGetProperty("confidence", out var confidence) || confidence.GetDouble() < 0.8)
            return null;

        return FromCoordinate(feature.GetProperty("geometry").GetProperty("coordinates"));
    }

    public async Task<(MapPoint[] Track, RouteLegResponse[] Legs)> RouteAsync(
        MapPoint[] points, string[] labels, CancellationToken ct)
    {
        var local = configuration["Maps:TrackBuilderUrl"];
        if (string.IsNullOrWhiteSpace(local) && string.IsNullOrWhiteSpace(Key))
            return ([], []);

        const string endpoint = "v2/directions/foot-walking/geojson";
        using var request = new HttpRequestMessage(HttpMethod.Post, string.IsNullOrWhiteSpace(local)
            ? endpoint : new Uri(new Uri(local), endpoint).ToString());
        if (string.IsNullOrWhiteSpace(local))
            request.Headers.TryAddWithoutValidation("Authorization", Key);
        var payload = JsonSerializer.Serialize(new
        {
            coordinates = points.Select(point => new[] { point.Longitude, point.Latitude }),
            instructions = false
        });
        request.Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");
        using var json = await SendAsync(request, ct);
        if (json is null)
            return ([], []);

        var features = json.RootElement.GetProperty("features");
        if (features.GetArrayLength() == 0)
            return ([], []);

        var feature = features[0];
        var track = feature.GetProperty("geometry").GetProperty("coordinates").EnumerateArray()
            .Select(FromCoordinate).ToArray();
        var segments = feature.GetProperty("properties").GetProperty("segments");
        if (segments.GetArrayLength() != labels.Length)
            return ([], []);

        var legs = new RouteLegResponse[labels.Length];
        for (var index = 0; index < legs.Length; index++)
            legs[index] = new(labels[index], segments[index].GetProperty("distance").GetDouble(),
                segments[index].GetProperty("duration").GetDouble());
        return (track, legs);
    }

    private async Task<JsonDocument?> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using var response = await client.SendAsync(request, ct);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<JsonDocument>(ct) : null;
    }

    private static MapPoint FromCoordinate(JsonElement coordinate)
    {
        return new MapPoint(coordinate[1].GetDouble(), coordinate[0].GetDouble());
    }
}
