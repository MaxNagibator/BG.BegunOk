namespace BG.BegunOk.Logistic.Geo.Api;

/// <summary>
/// Длина и время отдельного участка пешего маршрута.
/// </summary>
public sealed record RouteLegResponse(string Kind, double Meters, double Seconds);
