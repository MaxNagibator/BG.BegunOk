namespace BG.BegunOk.Orders.Bll.Models;

/// <summary>
/// Карточка покупательского каталога и её связь со складом.
/// </summary>
public sealed record Product(string Id, string Article, string Name, string Category, string Size, int Price,
    string Icon, string Color, long Revision, bool IsDeleted, bool WarehouseSyncPending);
