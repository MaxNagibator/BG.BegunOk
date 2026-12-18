using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Api.Dto.Suppliers;

/// <summary>
/// Карточка поставщика.
/// </summary>
/// <param name="Id">Идентификатор поставщика.</param>
/// <param name="Name">Название поставщика.</param>
/// <param name="Contact">Контактные данные.</param>
public sealed record SupplierResponse(Guid Id, string Name, string? Contact)
{
    public static SupplierResponse ToSupplierResponse(Supplier supplier)
    {
        return new SupplierResponse(supplier.Id, supplier.Name, supplier.Contact);
    }
}
