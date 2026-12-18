namespace BG.BegunOk.Orders.Api.Dto.Orders;

/// <summary>
/// Позиция запроса заказа.
/// </summary>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Quantity">Количество единиц.</param>
public sealed record CartLineRequest(string? ProductId, int Quantity);
