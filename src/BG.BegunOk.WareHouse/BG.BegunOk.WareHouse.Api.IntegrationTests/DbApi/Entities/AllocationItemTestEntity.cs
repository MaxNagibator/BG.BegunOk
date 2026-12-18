namespace BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi.Entities;

/// <summary>
/// Позиция тестового резерва.
/// </summary>
/// <param name="CustomerId">Идентификатор покупателя.</param>
/// <param name="RequestId">Идентификатор складского запроса.</param>
/// <param name="ProductId">Идентификатор товара.</param>
/// <param name="Quantity">Количество в резерве.</param>
public sealed record AllocationItemTestEntity(Guid CustomerId, Guid RequestId, Guid ProductId, int Quantity) : BaseTestEntity;
