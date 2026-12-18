namespace BG.BegunOk.Orders.Bll.Models;

/// <summary>
/// Данные, которые сотрудник редактирует в каталоге.
/// </summary>
public sealed record ProductDetails(string Name, string Category, string Size, int Price);
