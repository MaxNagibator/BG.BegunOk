using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record SupplierMovementResponse(Guid SupplierId, string ProductId, int Quantity, bool Inbound, DateTime At)
{
    public static SupplierMovementResponse ToSupplierMovementResponse(SupplierMovement movement)
    {
        return new SupplierMovementResponse(movement.SupplierId, movement.ProductId, movement.Quantity,
            movement.Inbound, movement.At);
    }
}
