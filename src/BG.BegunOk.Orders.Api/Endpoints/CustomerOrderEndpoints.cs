using System.Security.Claims;

internal static class CustomerOrderEndpoints
{
    public static void MapCustomerOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders").RequireAuthorization("customer");
        group.MapGet("", List);
        group.MapGet("/{id:guid}", Get);
        group.MapPost("", Checkout);
    }

    private static OrderResponse[] List(ClaimsPrincipal user, Orders orders) =>
        orders.List().Where(order => order.CustomerId == CustomerId(user)).Select(OrderResponse.From).ToArray();

    private static IResult Get(Guid id, ClaimsPrincipal user, Orders orders) =>
        orders.Find(CustomerId(user), id) is { } order
            ? Results.Ok(OrderResponse.From(order)) : Results.NotFound();

    private static IResult Checkout(CheckoutRequest request, ClaimsPrincipal user, Catalog catalog, Orders orders)
    {
        var address = request.Address?.Trim();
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
            items.Sum(item => item.UnitPrice * item.Quantity), DateTimeOffset.UtcNow);
        var order = orders.GetOrAdd(candidate);

        if (order.Address != address || !order.Items.SequenceEqual(sortedItems))
            return Results.Conflict(new { message = "Этот идентификатор уже использован для другого заказа." });

        return ReferenceEquals(order, candidate)
            ? Results.Created($"/api/orders/{order.Id}", OrderResponse.From(order))
            : Results.Ok(OrderResponse.From(order));
    }

    private static Guid CustomerId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);
    private static IResult Invalid(string message) => Results.BadRequest(new { message });

    private sealed record CartLine(string? ProductId, int Quantity);
    private sealed record CheckoutRequest(Guid RequestId, string? Address, CartLine?[]? Items);
}
