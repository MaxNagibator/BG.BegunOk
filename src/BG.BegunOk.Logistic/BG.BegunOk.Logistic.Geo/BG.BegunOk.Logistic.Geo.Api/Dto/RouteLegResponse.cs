namespace BG.BegunOk.Logistic.Geo.Api.Dto;

/// <summary>
/// Длина и время отдельного участка пешего маршрута.
/// </summary>
public sealed record RouteLegResponse(string Kind, double Meters, double Seconds);
