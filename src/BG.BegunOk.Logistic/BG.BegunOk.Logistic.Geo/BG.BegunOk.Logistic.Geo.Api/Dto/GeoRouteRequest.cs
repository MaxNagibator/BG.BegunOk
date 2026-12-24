namespace BG.BegunOk.Logistic.Geo.Api.Dto;

/// <summary>
/// Данные, разрешённые логистикой для расчёта маршрута.
/// </summary>
public sealed record GeoRouteRequest(Guid CustomerId, Guid OrderId, string Address, Guid? CourierId, bool PickedUp, bool CustomerView = false, bool SummaryOnly = false);
