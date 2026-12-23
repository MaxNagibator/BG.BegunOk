namespace BG.BegunOk.Logistic.Repo.Models;

/// <summary>
/// Данные доставки, разрешённые для отправки в Geo.
/// </summary>
public sealed record TrackingOrder(string Address, Guid? CourierId, bool PickedUp);
