using BG.BegunOk.Orders.Bll.Models;

namespace BG.BegunOk.Orders.Bll;

/// <summary>
/// Хранилище каталога и атомарных изменений для синхронизации со складом.
/// </summary>
public interface ICatalogRepository
{
    Task<Product[]> GetProductsAsync(CancellationToken cancellationToken);
    Task<Product[]> GetProductsAsync(string[] ids, CancellationToken cancellationToken);
    Task<Product?> FindByIdAsync(string id, CancellationToken cancellationToken);
    Task<Product?> FindByArticleAsync(string article, CancellationToken cancellationToken);
    Task<bool> CreateAsync(string id, string article, ProductDetails details, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(string id, long revision, ProductDetails details, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(string id, long revision, CancellationToken cancellationToken);
}
