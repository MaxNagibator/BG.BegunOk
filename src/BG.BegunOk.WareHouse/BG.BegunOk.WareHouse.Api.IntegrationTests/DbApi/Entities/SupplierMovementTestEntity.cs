namespace BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi.Entities;

/// <summary>
/// Строка тестового журнала движений.
/// </summary>
/// <param name="Id">Номер записи, назначаемый базой.</param>
/// <param name="SupplierId">Идентификатор поставщика.</param>
/// <param name="ProductId">Идентификатор товара.</param>
/// <param name="Quantity">Количество товара.</param>
/// <param name="Inbound">Признак поступления.</param>
/// <param name="OccurredAt">Время операции в UTC.</param>
public sealed record SupplierMovementTestEntity(long Id, Guid SupplierId, Guid ProductId, int Quantity, bool Inbound, DateTime OccurredAt) : BaseTestEntity;
