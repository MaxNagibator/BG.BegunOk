using BG.BegunOk.WareHouse.Bll;
using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record StockMovementResponse(Guid CustomerId, Guid RequestId, Dictionary<string, int> Items,
    string Status, DateTime? ExpiresAt)
{
    public static StockMovementResponse ToAllocationResponse(Allocation allocation)
    {
        return new StockMovementResponse(allocation.CustomerId, allocation.RequestId, allocation.Items,
            allocation.ExpiresAt is null ? "written_off" : "reserved", allocation.ExpiresAt);
    }

    public static StockMovementResponse ToMovementResponse(StockMovement movement)
    {
        return new StockMovementResponse(movement.CustomerId, movement.RequestId, movement.Items,
            movement.Status, movement.ExpiresAt);
    }
}
