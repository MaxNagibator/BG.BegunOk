using BG.BegunOk.WareHouse.Repo.Models;

namespace BG.BegunOk.WareHouse.Repo.Repositories;

public interface IProductRepository
{
    Product? FindProduct(string article);
    Product? FindProduct(Guid id);
    IReadOnlyList<Product> GetProducts(bool includeDeleted = false);
    bool CreateProduct(string id, string name);
    void SyncCatalogProduct(string article, string name, long revision);

    bool UpdateProduct(Guid id, string name);
    bool DeleteProduct(Guid id);
    void UpdateAvailable(string article, int available);
}
