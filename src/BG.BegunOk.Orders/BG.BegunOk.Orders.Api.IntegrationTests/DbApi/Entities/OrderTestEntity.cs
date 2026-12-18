namespace BG.BegunOk.Orders.Api.IntegrationTests.DbApi.Entities;

/// <summary>
/// Запись заказа, подготовленная для тестового сценария.
/// </summary>
public sealed record OrderTestEntity(Guid Id, Guid CustomerId, string Payload, DateTimeOffset CreatedAt) : BaseTestEntity;
