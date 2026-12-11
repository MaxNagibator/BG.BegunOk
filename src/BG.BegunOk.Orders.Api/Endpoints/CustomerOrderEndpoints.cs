using System.Net;
using System.Security.Claims;

internal static class CustomerOrderEndpoints
{
    public static void MapCustomerOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders").RequireAuthorization("customer");
        group.MapGet("", List);
        group.MapGet("/{id:guid}", Get);
        group.MapPost("", (CheckoutRequest request, ClaimsPrincipal user, Catalog catalog, Orders orders,
            WarehouseClient warehouse, CancellationToken cancellationToken) =>
            Allocate(request, user, catalog, orders, warehouse, checkout: true, cancellationToken));
        group.MapPost("/reserve", (CheckoutRequest request, ClaimsPrincipal user, Catalog catalog, Orders orders,
            WarehouseClient warehouse, CancellationToken cancellationToken) =>
            Allocate(request, user, catalog, orders, warehouse, checkout: false, cancellationToken));
    }

    private static OrderResponse[] List(ClaimsPrincipal user, Orders orders) =>
        orders.List().Where(order => order.CustomerId == CustomerId(user)).Select(OrderResponse.From).ToArray();

    private static IResult Get(Guid id, ClaimsPrincipal user, Orders orders) =>
        orders.Find(CustomerId(user), id) is { } order
            ? Results.Ok(OrderResponse.From(order)) : Results.NotFound();

    private static async Task<IResult> Allocate(CheckoutRequest request, ClaimsPrincipal user, Catalog catalog,
        Orders orders, WarehouseClient warehouse, bool checkout, CancellationToken cancellationToken)
    {
        var address = request.Address?.Trim();
        var paymentMethod = request.PaymentMethod ?? "mock";
        if (paymentMethod is not ("mock" or "card" or "sbp"))
            return Invalid("Выберите способ оплаты.");

        if (request.RequestId == Guid.Empty || address is not { Length: >= 5 and <= 240 } ||
            request.Items is not { Length: > 0 } || request.Items.Length > Catalog.Products.Count)
            return Invalid("Проверьте адрес доставки и корзину.");

        var items = new List<OrderItem>();
        var seen = new HashSet<string>();
        foreach (var line in request.Items)
        {
            if (line?.ProductId is null || line.Quantity is < 1 or > 20 ||
                !seen.Add(line.ProductId) || catalog.Get(line.ProductId) is not { } product)
                return Invalid("Проверьте товары и количество в корзине.");

            items.Add(new OrderItem(product.Id, product.Name, product.Price, line.Quantity));
        }

        var sortedItems = items.OrderBy(item => item.ProductId, StringComparer.Ordinal).ToArray();
        var candidate = new Order(request.RequestId, CustomerId(user), address, sortedItems,
            items.Sum(item => item.UnitPrice * item.Quantity), DateTimeOffset.UtcNow, PaymentMethod: paymentMethod);
        var order = orders.Find(candidate.CustomerId, candidate.Id);
        if (order is null)
        {
            var result = await warehouse.AllocateAsync(candidate, checkout, cancellationToken);
            if (result == HttpStatusCode.Conflict)
                return Results.Conflict(new { message = "Товара недостаточно или состав резерва уже изменился." });
            if (result != HttpStatusCode.NoContent)
                return Results.Json(new { message = "Склад временно недоступен." }, statusCode: 503);
            if (!checkout)
                return Results.NoContent();

            order = orders.GetOrAdd(candidate);
        }

        if (order.Address != address || order.PaymentMethod != paymentMethod || !order.Items.SequenceEqual(sortedItems))
            return Results.Conflict(new { message = "Этот идентификатор уже использован для другого заказа." });

        if (!checkout) return Results.Conflict(new { message = "Заказ уже оформлен." });

        return ReferenceEquals(order, candidate)
            ? Results.Created($"/api/orders/{order.Id}", OrderResponse.From(order))
            : Results.Ok(OrderResponse.From(order));
    }

    private static Guid CustomerId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);
    private static IResult Invalid(string message) => Results.BadRequest(new { message });

    private sealed record CartLine(string? ProductId, int Quantity);
    private sealed record CheckoutRequest(Guid RequestId, string? Address, CartLine?[]? Items, string? PaymentMethod);
}
