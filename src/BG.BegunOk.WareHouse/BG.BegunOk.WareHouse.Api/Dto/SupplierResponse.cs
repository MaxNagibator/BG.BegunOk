using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record SupplierResponse(Guid Id, string Name, string? Contact)
{
    public static SupplierResponse ToSupplierResponse(Supplier supplier)
    {
        return new SupplierResponse(supplier.Id, supplier.Name, supplier.Contact);
    }
}
