using BG.BegunOk.Orders.Bll.Models;

namespace BG.BegunOk.Orders.Bll.Services;

public sealed class OrderService(ICatalogRepository catalog, IOrderRepository orders, IWarehouse warehouse)
{
    public async Task<OrderOperation> AllocateAsync(CheckoutCommand request, Guid customerId, bool checkout,
        CancellationToken cancellationToken)
    {
        var address = request.Address?.Trim();
        var paymentMethod = request.PaymentMethod ?? "mock";
        if (paymentMethod is not ("mock" or "card" or "sbp"))
            throw new BusinessInvalidInputException("Выберите способ оплаты.");

        if (request.RequestId == Guid.Empty || address is not { Length: >= 5 and <= 240 } ||
            request.Items is not { Length: > 0 and <= 100 })
            throw new BusinessInvalidInputException("Проверьте адрес доставки и корзину.");

        var quantities = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in request.Items)
        {
            if (line?.ProductId is not { Length: > 0 and <= 80 } || line.Quantity is < 1 or > 20 ||
                !quantities.TryAdd(line.ProductId, line.Quantity))
                throw new BusinessInvalidInputException("Проверьте товары и количество в корзине.");
        }

        var saved = await orders.FindAsync(customerId, request.RequestId, cancellationToken);
        if (saved is not null)
            return ExistingOrder(saved, address, paymentMethod, quantities, checkout);

        var products = await catalog.GetProductsAsync(quantities.Keys.ToArray(), cancellationToken);
        if (products.Length != quantities.Count)
            throw new BusinessInvalidInputException("Один из товаров больше недоступен.");

        var items = new List<OrderItem>();
        var articles = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var product in products)
        {
            var quantity = quantities[product.Id];
            items.Add(new OrderItem(product.Id, product.Name, product.Price, quantity));
            articles.Add(product.Article, quantity);
        }

        var sortedItems = items.OrderBy(item => item.ProductId, StringComparer.Ordinal).ToArray();
        var candidate = new Order(request.RequestId, customerId, address, sortedItems,
            items.Sum(item => item.UnitPrice * item.Quantity), DateTimeOffset.UtcNow, PaymentMethod: paymentMethod);
        var result = await warehouse.AllocateAsync(candidate, articles, checkout, cancellationToken);
        if (result == AllocationResult.Conflict)
            throw new BusinessConflictException("Товара недостаточно или состав резерва уже изменился.");
        if (result != AllocationResult.Allocated)
            throw new BusinessUnavailableException("Склад временно недоступен.");
        if (!checkout)
            return new(OrderOutcome.Reserved);

        if (await orders.TryAddAsync(candidate, cancellationToken))
            return new(OrderOutcome.Created, candidate);

        saved = await orders.FindAsync(customerId, request.RequestId, cancellationToken)
            ?? throw new InvalidOperationException("The existing order could not be loaded.");
        return ExistingOrder(saved, address, paymentMethod, quantities, checkout);
    }

    private static OrderOperation ExistingOrder(Order saved, string address, string paymentMethod,
        IReadOnlyDictionary<string, int> quantities, bool checkout)
    {
        if (saved.Address != address || saved.PaymentMethod != paymentMethod ||
            saved.Items.Length != quantities.Count || saved.Items.Any(item =>
                !quantities.TryGetValue(item.ProductId, out var quantity) || item.Quantity != quantity))
            throw new BusinessConflictException("Этот идентификатор уже использован для другого заказа.");

        if (!checkout)
            throw new BusinessConflictException("Заказ уже оформлен.");

        return new(OrderOutcome.Found, saved);
    }
}
