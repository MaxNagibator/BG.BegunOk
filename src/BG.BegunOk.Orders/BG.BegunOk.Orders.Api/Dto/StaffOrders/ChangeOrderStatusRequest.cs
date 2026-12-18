namespace BG.BegunOk.Orders.Api.Dto.StaffOrders;

/// <summary>
/// Запрос на изменение статуса заказа.
/// </summary>
/// <param name="Status">Новый статус исполнения.</param>
public sealed record ChangeOrderStatusRequest(string? Status);
