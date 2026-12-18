using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Api.Dto.SupplierMovements;

/// <summary>
/// Складское движение с поставщиком.
/// </summary>
/// <param name="SupplierId">Идентификатор поставщика.</param>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Quantity">Количество единиц.</param>
/// <param name="Inbound">Признак поступления товара.</param>
/// <param name="At">Время операции в UTC.</param>
public sealed record SupplierMovementResponse(Guid SupplierId, string ProductId, int Quantity, bool Inbound, DateTime At)
{
    public static SupplierMovementResponse ToSupplierMovementResponse(SupplierMovement movement)
    {
        return new SupplierMovementResponse(movement.SupplierId, movement.ProductId, movement.Quantity,
            movement.Inbound, movement.At);
    }
}
