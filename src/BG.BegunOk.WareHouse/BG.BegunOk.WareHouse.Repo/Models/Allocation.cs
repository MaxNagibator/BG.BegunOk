namespace BG.BegunOk.WareHouse.Repo.Models;

public sealed record Allocation(Guid CustomerId, Guid RequestId, DateTime? ExpiresAt, Dictionary<string, int> Items);
