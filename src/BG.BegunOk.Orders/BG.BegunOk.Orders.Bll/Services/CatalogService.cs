using BG.BegunOk.Orders.Bll.Models;

namespace BG.BegunOk.Orders.Bll.Services;

/// <summary>
/// Управляет карточками заказов и контролирует повторные изменения.
/// </summary>
public sealed class CatalogService(ICatalogRepository repository)
{
    public Task<Product[]> GetProductsAsync(CancellationToken cancellationToken)
    {
        return repository.GetProductsAsync(cancellationToken);
    }

    public async Task<Product> CreateAsync(string article, ProductDetails details, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid().ToString();
        if (await repository.CreateAsync(id, article, details, cancellationToken))
            return (await repository.FindByIdAsync(id, cancellationToken))!;

        var existing = await repository.FindByArticleAsync(article, cancellationToken);
        if (existing is { IsDeleted: false } && Matches(existing, details))
            return existing;

        throw new BusinessConflictException("Артикул уже закреплён за карточкой каталога.");
    }

    public async Task UpdateAsync(string id, long revision, ProductDetails details, CancellationToken cancellationToken)
    {
        var existing = await repository.FindByIdAsync(id, cancellationToken);
        if (existing is null || existing.IsDeleted)
            throw new BusinessNotFoundException("Товар не найден.");
        if (Matches(existing, details))
            return;
        if (await repository.UpdateAsync(id, revision, details, cancellationToken))
            return;

        var current = await repository.FindByIdAsync(id, cancellationToken);
        if (current is { IsDeleted: false } && Matches(current, details))
            return;

        throw new BusinessConflictException("Карточка уже изменилась. Обновите список товаров.");
    }

    public async Task DeleteAsync(string id, long revision, CancellationToken cancellationToken)
    {
        var existing = await repository.FindByIdAsync(id, cancellationToken);
        if (existing is null)
            throw new BusinessNotFoundException("Товар не найден.");
        if (existing.IsDeleted || await repository.DeleteAsync(id, revision, cancellationToken))
            return;
        if (await repository.FindByIdAsync(id, cancellationToken) is { IsDeleted: true })
            return;

        throw new BusinessConflictException("Карточка уже изменилась. Обновите список товаров.");
    }

    private static bool Matches(Product product, ProductDetails details)
    {
        return product.Name == details.Name && product.Category == details.Category &&
            product.Size == details.Size && product.Price == details.Price;
    }
}
