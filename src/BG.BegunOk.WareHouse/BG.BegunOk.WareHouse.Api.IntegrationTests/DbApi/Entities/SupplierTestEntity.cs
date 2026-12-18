namespace BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi.Entities;

/// <summary>
/// Поставщик, подготовленный для тестового сценария.
/// </summary>
/// <param name="Id">Идентификатор поставщика.</param>
/// <param name="Name">Название поставщика.</param>
/// <param name="Contact">Контактные данные.</param>
public sealed record SupplierTestEntity(Guid Id, string Name, string? Contact) : BaseTestEntity;
