namespace BG.BegunOk.WareHouse.Api.IntegrationTests.DbApi.Entities;

/// <summary>
/// Товар, подготовленный для тестового сценария.
/// </summary>
/// <param name="Id">Идентификатор товара.</param>
/// <param name="Article">Уникальный артикул.</param>
/// <param name="Name">Название товара.</param>
/// <param name="Available">Исходный доступный остаток.</param>
/// <param name="IsDeleted">Признак удаления.</param>
public sealed record ProductTestEntity(Guid Id, string Article, string? Name, int Available, bool IsDeleted) : BaseTestEntity
{
    /// <summary>
    /// Остаток с учётом движений и резервов тестового сценария.
    /// </summary>
    public int Available { get; set; } = Available;
}
