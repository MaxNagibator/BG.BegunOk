using BG.BegunOk.WareHouse.Api.Dto.Allocations;
using BG.BegunOk.WareHouse.Bll.Services;
using BG.BegunOk.WareHouse.Api.Dto;
using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Controllers;

public static class AllocationsController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/stock/{customerId:guid}/{requestId:guid}", AllocateStock)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(400)
            .Produces<ErrorResponse>(409);
    }

    public static void MapReadRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/allocations", GetAllocations);
    }

    private static StockMovementResponse[] GetAllocations(AllocationService allocations)
    {
        return Array.ConvertAll(allocations.GetAllocations().ToArray(), StockMovementResponse.ToAllocationResponse);
    }

    private static IResult AllocateStock(Guid customerId, Guid requestId, StockRequest request, AllocationService allocations)
    {
        if (customerId == Guid.Empty || requestId == Guid.Empty || request.Items is not { Count: > 0 })
            throw new BusinessInvalidInputException("Укажите заказ и положительное количество каждого товара.");
    
        foreach (var (id, quantity) in request.Items)
            if (string.IsNullOrWhiteSpace(id) || quantity <= 0)
                throw new BusinessInvalidInputException("Укажите заказ и положительное количество каждого товара.");
    
        allocations.Allocate((customerId, requestId), request.Items, request.Checkout);
        return Results.NoContent();
    }
}
