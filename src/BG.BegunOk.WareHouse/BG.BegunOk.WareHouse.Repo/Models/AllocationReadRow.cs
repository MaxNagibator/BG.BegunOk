namespace BG.BegunOk.WareHouse.Repo.Models;

public sealed record AllocationReadRow(Guid CustomerId, Guid RequestId, DateTime? ExpiresAt, string? Article, int? Quantity);
