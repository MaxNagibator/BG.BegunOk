using BG.BegunOk.Logistic.Repo.Models;

namespace BG.BegunOk.Logistic.Api.Dto.Tracking;

/// <summary>
/// Название и точка выдачи заказов.
/// </summary>
public sealed record WarehouseRequest(string Name, MapPoint Point);
