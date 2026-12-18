using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.ApiClient.Dto;

/// <summary>
/// Запрос на изменение статуса заказа.
/// </summary>
/// <param name="Status">Новый статус исполнения.</param>
public sealed record ChangeOrderStatusRequest(
    [property: JsonPropertyName("status")] string? Status);
