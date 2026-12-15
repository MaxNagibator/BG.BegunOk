using BG.BegunOk.WareHouse.Api.Dto;
using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Controllers;

public static class SuppliersController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/suppliers", GetSuppliers);
        endpoints.MapPost("/suppliers", SaveSupplier);
    }

    private static SupplierResponse[] GetSuppliers(SupplierService service)
    {
        return Array.ConvertAll(service.GetSuppliers().ToArray(), SupplierResponse.ToSupplierResponse);
    }

    private static IResult SaveSupplier(SupplierCardRequest request, SupplierService suppliers)
    {
        request = request with { Name = request.Name?.Trim(), Contact = request.Contact?.Trim() };
        if (!RequestValidation.IsValid(request))
            throw new BusinessInvalidInputException("Укажите название поставщика и проверьте длину контакта.");

        if (request.Id is Guid id)
            suppliers.UpdateSupplier(id, request.Name!, request.Contact);
        else
            suppliers.RegisterSupplier(request.Name!, request.Contact);

        return Results.NoContent();
    }
}
