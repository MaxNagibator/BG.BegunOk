namespace BG.BegunOk.WareHouse.Repo.Models;

public sealed record AllocationHeader(Guid CustomerId, Guid RequestId, DateTime? ExpiresAt);
