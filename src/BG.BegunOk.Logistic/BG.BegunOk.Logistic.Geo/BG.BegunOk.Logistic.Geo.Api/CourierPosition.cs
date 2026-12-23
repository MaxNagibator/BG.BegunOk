namespace BG.BegunOk.Logistic.Geo.Api;

/// <summary>
/// Геопозиция и время её получения.
/// </summary>
public sealed record CourierPosition(MapPoint Point, DateTimeOffset UpdatedAt);
