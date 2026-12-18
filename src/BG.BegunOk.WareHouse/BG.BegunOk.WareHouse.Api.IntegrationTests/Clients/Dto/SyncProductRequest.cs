namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Контракт обновления складской карточки из заказов.
/// </summary>
public sealed record SyncProductRequest(string Article, string Name, long Revision);
