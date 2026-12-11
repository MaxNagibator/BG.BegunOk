using BG.BegunOk.WareHouse.Bll;

internal static class WarehouseEndpoints
{
    public static void MapWarehouseEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/warehouse").RequireAuthorization("warehouse.manage");
        group.MapGet("/stock", (Inventory inventory) => inventory.Snapshot());
        group.MapPost("/receipts", (Receipt request, Inventory inventory) =>
        {
            if (string.IsNullOrWhiteSpace(request.ProductId) || request.Quantity <= 0)
                return Results.BadRequest(new { message = "Укажите товар и положительное количество." });

            return inventory.Receive(request.ProductId, request.Quantity)
                ? Results.NoContent()
                : Results.Conflict(new { message = "Товар не найден или превышен лимит остатка." });
        });
    }

    private sealed record Receipt(string? ProductId, int Quantity);
}
