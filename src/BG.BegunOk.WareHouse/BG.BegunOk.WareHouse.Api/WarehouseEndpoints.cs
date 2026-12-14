using BG.BegunOk.WareHouse.Bll;

internal static class WarehouseEndpoints
{
    public static void MapWarehouseEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/warehouse").RequireAuthorization("warehouse.manage");
        group.MapGet("/stock", (Inventory inventory) => inventory.Snapshot());
        group.MapPost("/products", (ProductCard request, Inventory inventory) =>
        {
            var id = request.Id?.Trim();
            var name = request.Name?.Trim();
            if (id is not { Length: > 0 and <= 80 } || name is not { Length: > 0 and <= 160 })
                return Results.BadRequest(new { message = "Укажите артикул и название товара." });

            if (request.Edit)
                return inventory.UpdateProduct(id, name)
                    ? Results.NoContent()
                    : Results.NotFound(new { message = "Товар не найден." });

            return inventory.RegisterProduct(id, name)
                ? Results.NoContent()
                : Results.Conflict(new { message = "Карточка с таким артикулом уже существует." });
        });
        group.MapPost("/suppliers", (SupplierCard request, Inventory inventory) =>
        {
            var name = request.Name?.Trim();
            var contact = request.Contact?.Trim();
            if (name is not { Length: > 0 and <= 160 } || contact is { Length: > 200 })
                return Results.BadRequest(new { message = "Укажите название поставщика и проверьте длину контакта." });

            if (request.Id is Guid id)
                return inventory.UpdateSupplier(id, name, contact)
                    ? Results.NoContent()
                    : Results.NotFound(new { message = "Поставщик не найден." });

            inventory.RegisterSupplier(name, contact);
            return Results.NoContent();
        });
        group.MapPost("/supplier-movements", (SupplierOperation request, Inventory inventory) =>
        {
            if (request.SupplierId == Guid.Empty || string.IsNullOrWhiteSpace(request.ProductId) ||
                request.Quantity <= 0 || request.Direction is not ("inbound" or "outbound"))
                return Results.BadRequest(new { message = "Укажите поставщика, товар, операцию и количество." });

            return inventory.MoveStock(request.SupplierId, request.ProductId, request.Quantity, request.Direction == "inbound")
                ? Results.NoContent()
                : Results.Conflict(new { message = "Проверьте товар, поставщика и доступный остаток." });
        });
        group.MapPost("/receipts", (Receipt request, Inventory inventory) =>
        {
            if (string.IsNullOrWhiteSpace(request.ProductId) || request.Quantity <= 0)
                return Results.BadRequest(new { message = "Укажите товар и положительное количество." });

            return inventory.Receive(request.ProductId, request.Quantity)
                ? Results.NoContent()
                : Results.Conflict(new { message = "Товар не найден или превышен лимит остатка." });
        });
    }

    private sealed record ProductCard(string? Id, string? Name, bool Edit = false);
    private sealed record SupplierCard(string? Name, string? Contact, Guid? Id = null);
    private sealed record SupplierOperation(Guid SupplierId, string? ProductId, int Quantity, string? Direction);
    private sealed record Receipt(string? ProductId, int Quantity);
}
