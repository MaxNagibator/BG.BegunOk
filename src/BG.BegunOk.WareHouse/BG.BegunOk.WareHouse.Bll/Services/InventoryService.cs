using BG.BegunOk.WareHouse.Bll.Models;
using BG.BegunOk.WareHouse.Repo;

namespace BG.BegunOk.WareHouse.Bll.Services;

public sealed class InventoryService(UnitOfWorkFactory unitOfWorkFactory)
{
    public StockBalance[] GetBalances()
    {
        using var unitOfWork = unitOfWorkFactory.BeginTransaction();
        unitOfWork.Allocations.ReleaseExpiredAllocations(DateTime.UtcNow);
        var reserved = new Dictionary<string, long>();
        var writtenOff = new Dictionary<string, long>();
        foreach (var allocation in unitOfWork.Allocations.ListAllocations())
        {
            var totals = allocation.ExpiresAt is not null ? reserved : writtenOff;
            foreach (var (article, quantity) in allocation.Items)
                totals[article] = totals.GetValueOrDefault(article) + quantity;
        }

        var balances = new SortedDictionary<string, StockBalance>(StringComparer.Ordinal);
        foreach (var product in unitOfWork.Products.GetProducts())
        {
            balances.Add(product.Article, new StockBalance(product.Article, product.Available,
                reserved.GetValueOrDefault(product.Article), writtenOff.GetValueOrDefault(product.Article)));
        }

        unitOfWork.Commit();
        return balances.Values.ToArray();
    }
}
