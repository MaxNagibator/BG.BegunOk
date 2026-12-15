namespace BG.BegunOk.WareHouse.Repo.Models;

public sealed record SupplierMovement(Guid SupplierId, string ProductId, int Quantity, bool Inbound, DateTime At);
