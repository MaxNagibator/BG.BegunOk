namespace BG.BegunOk.Logistic.Geo.Api;

/// <summary>
/// Единственный пункт выдачи заказов.
/// </summary>
public sealed record WarehousePoint(string Name, MapPoint Point);
