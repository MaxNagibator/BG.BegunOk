using BG.BegunOk.WareHouse.Repo.Models;
using BG.BegunOk.WareHouse.Repo.Repositories;
using BG.BegunOk.WareHouse.Repo;

namespace BG.BegunOk.WareHouse.Bll.Services;

public sealed class ProductService(UnitOfWorkFactory unitOfWorkFactory, PostgresProductReader productReader)
{
    public void RegisterProduct(string id, string name)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        var created = unitOfWork.Products.CreateProduct(id, name);
        unitOfWork.Commit();
        if (!created)
            throw new BusinessConflictException("Карточка с таким артикулом уже существует.");
    }

    /// <summary>
    /// Применяет новую версию карточки каталога, сохраняя складские остатки.
    /// </summary>
    public void SyncCatalogProduct(string article, string name, long revision)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        unitOfWork.Products.SyncCatalogProduct(article, name, revision);
        unitOfWork.Commit();
    }

    public void UpdateProduct(Guid id, string name)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        var updated = unitOfWork.Products.UpdateProduct(id, name);
        unitOfWork.Commit();
        if (!updated)
            throw new BusinessNotFoundException("Товар не найден.");
    }

    public IReadOnlyList<Product> GetProducts()
    {
        return productReader.GetProducts();
    }

    public void DeleteProduct(Guid id)
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        unitOfWork.Allocations.ReleaseExpiredAllocations(DateTime.UtcNow);
        var product = unitOfWork.Products.FindProduct(id);
        var deleted = product is not null && unitOfWork.Products.DeleteProduct(id);
        unitOfWork.Commit();

        if (product is null)
            throw new BusinessNotFoundException("Товар не найден.");

        if (!deleted)
            throw new BusinessConflictException("Товар с остатком или активным резервом удалить нельзя.");
    }
}
