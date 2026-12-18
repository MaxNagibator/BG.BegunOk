using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Запрос на изменение статуса заказа.
/// </summary>
/// <param name="Status">Новый статус исполнения.</param>
public sealed record ChangeOrderStatusRequest(
    [property: JsonPropertyName("status")] string? Status);
