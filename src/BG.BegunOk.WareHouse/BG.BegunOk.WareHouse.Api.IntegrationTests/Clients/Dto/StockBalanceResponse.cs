using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Остаток по товару.
/// </summary>
/// <param name="ProductId">Артикул товара.</param>
/// <param name="Available">Доступное количество.</param>
/// <param name="Reserved">Количество в активных резервах.</param>
/// <param name="WrittenOff">Количество, списанное по заказам.</param>
public sealed record StockBalanceResponse(
    [property: JsonPropertyName("productId"), JsonRequired] string ProductId,
    [property: JsonPropertyName("available"), JsonRequired] int Available,
    [property: JsonPropertyName("reserved"), JsonRequired] long Reserved,
    [property: JsonPropertyName("writtenOff"), JsonRequired] long WrittenOff);
