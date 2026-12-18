namespace BG.BegunOk.WareHouse.Api.Dto.Allocations;

/// <summary>
/// Запрос на резервирование или списание.
/// </summary>
/// <param name="Items">Количество единиц по артикулам.</param>
/// <param name="Checkout">Списать товар при подтверждении заказа.</param>
public sealed record StockRequest(Dictionary<string, int>? Items, bool Checkout);
