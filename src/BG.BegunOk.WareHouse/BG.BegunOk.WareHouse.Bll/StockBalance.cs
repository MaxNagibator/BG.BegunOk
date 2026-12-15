namespace BG.BegunOk.WareHouse.Bll;

public sealed record StockBalance(string ProductId, int Available, long Reserved, long WrittenOff);
