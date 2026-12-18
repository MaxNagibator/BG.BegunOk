namespace BG.BegunOk.Orders.Repo.Models;

/// <summary>
/// Версия карточки, ожидающая доставки на склад.
/// </summary>
public sealed record CatalogOutboxEntry(string ProductId, string Article, string Name, long Revision);
