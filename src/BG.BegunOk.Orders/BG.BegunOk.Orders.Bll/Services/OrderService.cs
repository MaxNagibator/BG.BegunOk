using BG.BegunOk.Orders.Bll.Models;

namespace BG.BegunOk.Orders.Bll.Services;

public sealed class OrderService(Catalog catalog, IOrderRepository orders, IWarehouse warehouse)
{
    public async Task<OrderOperation> AllocateAsync(CheckoutCommand request, Guid customerId, bool checkout,
        CancellationToken cancellationToken)
    {
        var address = request.Address?.Trim();
        var paymentMethod = request.PaymentMethod ?? "mock";
        if (paymentMethod is not ("mock" or "card" or "sbp"))
            throw new BusinessInvalidInputException("Выберите способ оплаты.");

        if (request.RequestId == Guid.Empty || address is not { Length: >= 5 and <= 240 } ||
            request.Items is not { Length: > 0 } || request.Items.Length > Catalog.Products.Count)
            throw new BusinessInvalidInputException("Проверьте адрес доставки и корзину.");

        var items = new List<OrderItem>();
        var seen = new HashSet<string>();
        foreach (var line in request.Items)
        {
            if (line?.ProductId is null || line.Quantity is < 1 or > 20 ||
                !seen.Add(line.ProductId) || catalog.Get(line.ProductId) is not { } product)
                throw new BusinessInvalidInputException("Проверьте товары и количество в корзине.");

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
                throw new BusinessConflictException("Товара недостаточно или состав резерва уже изменился.");
            if (result != AllocationResult.Allocated)
                throw new BusinessUnavailableException("Склад временно недоступен.");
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
            throw new BusinessConflictException("Этот идентификатор уже использован для другого заказа.");

        if (!checkout) throw new BusinessConflictException("Заказ уже оформлен.");

        return ReferenceEquals(order, candidate)
            ? new(OrderOutcome.Created, order)
            : new(OrderOutcome.Found, order);
    }
}
