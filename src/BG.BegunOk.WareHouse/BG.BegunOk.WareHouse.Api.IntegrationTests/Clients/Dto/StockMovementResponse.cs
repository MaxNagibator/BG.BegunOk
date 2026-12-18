using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Резерв или списание по заказу.
/// </summary>
/// <param name="CustomerId">Идентификатор покупателя.</param>
/// <param name="RequestId">Идентификатор складского запроса.</param>
/// <param name="Items">Количество единиц по артикулам.</param>
/// <param name="Status">Статус резерва или списания.</param>
/// <param name="ExpiresAt">Время окончания резерва в UTC.</param>
public sealed record StockMovementResponse(
    [property: JsonPropertyName("customerId"), JsonRequired] Guid CustomerId,
    [property: JsonPropertyName("requestId"), JsonRequired] Guid RequestId,
    [property: JsonPropertyName("items"), JsonRequired] Dictionary<string, int> Items,
    [property: JsonPropertyName("status"), JsonRequired] string Status,
    [property: JsonPropertyName("expiresAt"), JsonRequired] DateTime? ExpiresAt);
