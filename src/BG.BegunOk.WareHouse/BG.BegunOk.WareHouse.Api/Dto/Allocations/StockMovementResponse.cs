using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Api.Dto.Allocations;

/// <summary>
/// Резерв или списание по заказу.
/// </summary>
/// <param name="CustomerId">Идентификатор покупателя.</param>
/// <param name="RequestId">Идентификатор складского запроса.</param>
/// <param name="Items">Количество единиц по артикулам.</param>
/// <param name="Status">Статус резерва или списания.</param>
/// <param name="ExpiresAt">Время окончания резерва в UTC.</param>
public sealed record StockMovementResponse(Guid CustomerId, Guid RequestId, Dictionary<string, int> Items,
    string Status, DateTime? ExpiresAt)
{
    public static StockMovementResponse ToAllocationResponse(Allocation allocation)
    {
        return new StockMovementResponse(allocation.CustomerId, allocation.RequestId, allocation.Items,
            allocation.ExpiresAt is null ? "written_off" : "reserved", allocation.ExpiresAt);
    }
}
