using BG.BegunOk.Logistic.Geo.Api.Models;

namespace BG.BegunOk.Logistic.Geo.Api.Dto;

/// <summary>
/// Актуальные точки, геометрия улиц и расчётное время прибытия.
/// </summary>
public sealed record TrackingResponse(MapPoint? Pickup, MapPoint? Destination, MapPoint? Courier,
    DateTimeOffset? PositionAt, MapPoint[] Track, RouteLegResponse[] Legs, DateTimeOffset? EstimatedArrival,
    string? Message);
