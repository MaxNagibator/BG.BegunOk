namespace BG.BegunOk.Orders.Bll;

public sealed class OrderService(Catalog catalog, IOrderRepository orders, IWarehouse warehouse)
{
    public async Task<OrderOperation> AllocateAsync(CheckoutRequest request, Guid customerId, bool checkout,
        CancellationToken cancellationToken)
    {
        var address = request.Address?.Trim();
        var paymentMethod = request.PaymentMethod ?? "mock";
        if (paymentMethod is not ("mock" or "card" or "sbp"))
            return new(OrderOutcome.Invalid, Message: "Выберите способ оплаты.");

        if (request.RequestId == Guid.Empty || address is not { Length: >= 5 and <= 240 } ||
            request.Items is not { Length: > 0 } || request.Items.Length > Catalog.Products.Count)
            return new(OrderOutcome.Invalid, Message: "Проверьте адрес доставки и корзину.");

        var items = new List<OrderItem>();
        var seen = new HashSet<string>();
        foreach (var line in request.Items)
        {
            if (line?.ProductId is null || line.Quantity is < 1 or > 20 ||
                !seen.Add(line.ProductId) || catalog.Get(line.ProductId) is not { } product)
                return new(OrderOutcome.Invalid, Message: "Проверьте товары и количество в корзине.");

            items.Add(new OrderItem(product.Id, product.Name, product.Price, line.Quantity));
        }

        var sortedItems = items.OrderBy(item => item.ProductId, StringComparer.Ordinal).ToArray();
        var candidate = new Order(request.RequestId, customerId, address, sortedItems,
            items.Sum(item => item.UnitPrice * item.Quantity), DateTimeOffset.UtcNow, PaymentMethod: paymentMethod);
        var order = await orders.FindAsync(candidate.CustomerId, candidate.Id, cancellationToken);
        if (order is null)
        {
            var result = await warehouse.AllocateAsync(candidate, checkout, cancellationToken);
            if (result == AllocationResult.Conflict)
                return new(OrderOutcome.Conflict, Message: "Товара недостаточно или состав резерва уже изменился.");
            if (result != AllocationResult.Allocated)
                return new(OrderOutcome.WarehouseUnavailable, Message: "Склад временно недоступен.");
            if (!checkout)
                return new(OrderOutcome.Reserved);

            order = await orders.TryAddAsync(candidate, cancellationToken)
                ? candidate
                : await orders.FindAsync(candidate.CustomerId, candidate.Id, cancellationToken)
                    ?? throw new InvalidOperationException("The existing order could not be loaded.");
        }

        var savedLines = order.Items.Select(item => (item.ProductId, item.UnitPrice, item.Quantity));
        var requestedLines = sortedItems.Select(item => (item.ProductId, item.UnitPrice, item.Quantity));
        if (order.Address != address || order.PaymentMethod != paymentMethod || !savedLines.SequenceEqual(requestedLines))
            return new(OrderOutcome.Conflict, Message: "Этот идентификатор уже использован для другого заказа.");

        if (!checkout) return new(OrderOutcome.Conflict, Message: "Заказ уже оформлен.");

        return ReferenceEquals(order, candidate)
            ? new(OrderOutcome.Created, order)
            : new(OrderOutcome.Found, order);
    }
}

public sealed record CartLine(string? ProductId, int Quantity);
public sealed record CheckoutRequest(Guid RequestId, string? Address, CartLine?[]? Items, string? PaymentMethod);
public sealed record OrderOperation(OrderOutcome Outcome, Order? Order = null, string? Message = null);

public enum OrderOutcome
{
    Invalid,
    Conflict,
    WarehouseUnavailable,
    Reserved,
    Created,
    Found
}
