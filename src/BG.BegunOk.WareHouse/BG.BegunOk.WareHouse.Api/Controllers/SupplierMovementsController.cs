using BG.BegunOk.WareHouse.Api.Dto.SupplierMovements;
using BG.BegunOk.WareHouse.Bll.Services;
using BG.BegunOk.WareHouse.Api.Dto;
using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Controllers;

public static class SupplierMovementsController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/supplier-movements", GetSupplierMovements);
        endpoints.MapPost("/supplier-movements", MoveStock)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(400)
            .Produces<ErrorResponse>(409);
    }

    private static SupplierMovementResponse[] GetSupplierMovements(SupplierMovementService service)
    {
        return Array.ConvertAll(service.GetSupplierMovements().ToArray(), SupplierMovementResponse.ToSupplierMovementResponse);
    }

    private static IResult MoveStock(SupplierOperationRequest request, SupplierMovementService movements)
    {
        if (request.SupplierId == Guid.Empty || !RequestValidation.IsValid(request))
            throw new BusinessInvalidInputException("Укажите поставщика, товар, операцию и количество.");

        movements.MoveStock(request.SupplierId, request.ProductId!, request.Quantity, request.Direction == "inbound");
        return Results.NoContent();
    }
}
