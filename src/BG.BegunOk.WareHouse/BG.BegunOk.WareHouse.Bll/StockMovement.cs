namespace BG.BegunOk.WareHouse.Bll;

public sealed record StockMovement(Guid CustomerId, Guid RequestId, Dictionary<string, int> Items,
    string Status, DateTime? ExpiresAt);
