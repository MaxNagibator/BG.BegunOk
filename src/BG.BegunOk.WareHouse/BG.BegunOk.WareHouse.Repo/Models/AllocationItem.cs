namespace BG.BegunOk.WareHouse.Repo.Models;

public sealed record AllocationItem(Guid CustomerId, Guid RequestId, string ProductId, int Quantity);
