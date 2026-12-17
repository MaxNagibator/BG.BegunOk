namespace BG.BegunOk.WareHouse.Bll.Models;

public sealed record StockBalance(string ProductId, int Available, long Reserved, long WrittenOff);
