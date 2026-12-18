using BG.BegunOk.WareHouse.Bll.Models;

namespace BG.BegunOk.WareHouse.Api.Dto.Inventory;

/// <summary>
/// Остаток по товару.
/// </summary>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Available">Доступное количество.</param>
/// <param name="Reserved">Количество в активных резервах.</param>
/// <param name="WrittenOff">Количество, списанное по заказам.</param>
public sealed record StockBalanceResponse(string ProductId, int Available, long Reserved, long WrittenOff)
{
    public static StockBalanceResponse ToBalanceResponse(StockBalance balance)
    {
        return new StockBalanceResponse(balance.ProductId, balance.Available, balance.Reserved, balance.WrittenOff);
    }
}
