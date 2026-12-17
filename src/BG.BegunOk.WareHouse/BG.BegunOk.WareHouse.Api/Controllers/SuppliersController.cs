using BG.BegunOk.WareHouse.Api.Dto.Suppliers;
using BG.BegunOk.WareHouse.Bll.Services;
using BG.BegunOk.WareHouse.Api.Dto;
using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Controllers;

public static class SuppliersController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/suppliers", GetSuppliers);
        endpoints.MapPost("/suppliers", CreateSupplier)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(400);
        endpoints.MapPut("/suppliers/{id:guid}", UpdateSupplier)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(400)
            .Produces<ErrorResponse>(404);
        endpoints.MapDelete("/suppliers/{id:guid}", DeleteSupplier)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(400)
            .Produces<ErrorResponse>(404)
            .Produces<ErrorResponse>(409);
    }

    private static SupplierResponse[] GetSuppliers(SupplierService service)
    {
        return Array.ConvertAll(service.GetSuppliers().ToArray(), SupplierResponse.ToSupplierResponse);
    }

    private static IResult CreateSupplier(SupplierCardRequest request, SupplierService suppliers)
    {
        var (name, contact) = ValidateSupplierCard(request);
        suppliers.RegisterSupplier(name, contact);
        return Results.NoContent();
    }

    private static IResult UpdateSupplier(Guid id, SupplierCardRequest request, SupplierService suppliers)
    {
        ValidateId(id);
        var (name, contact) = ValidateSupplierCard(request);
        suppliers.UpdateSupplier(id, name, contact);
        return Results.NoContent();
    }

    private static IResult DeleteSupplier(Guid id, SupplierService suppliers)
    {
        ValidateId(id);
        suppliers.DeleteSupplier(id);
        return Results.NoContent();
    }

    private static (string Name, string? Contact) ValidateSupplierCard(SupplierCardRequest request)
    {
        request = request with { Name = request.Name?.Trim(), Contact = request.Contact?.Trim() };
        if (!RequestValidation.IsValid(request))
            throw new BusinessInvalidInputException("Укажите название поставщика и проверьте длину контакта.");

        return (request.Name!, request.Contact);
    }

    private static void ValidateId(Guid id)
    {
        if (id == Guid.Empty)
            throw new BusinessInvalidInputException("Укажите идентификатор поставщика.");
    }
}
