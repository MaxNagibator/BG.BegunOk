using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record StockBalanceResponse(string ProductId, int Available, long Reserved, long WrittenOff)
{
    public static StockBalanceResponse ToBalanceResponse(StockBalance balance)
    {
        return new StockBalanceResponse(balance.ProductId, balance.Available, balance.Reserved, balance.WrittenOff);
    }
}
