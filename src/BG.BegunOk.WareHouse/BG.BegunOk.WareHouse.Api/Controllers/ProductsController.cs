using BG.BegunOk.WareHouse.Api.Dto.Products;
using BG.BegunOk.WareHouse.Bll.Services;
using BG.BegunOk.WareHouse.Api.Dto;
using BG.BegunOk.WareHouse.Bll;

namespace BG.BegunOk.WareHouse.Api.Controllers;

public static class ProductsController
{
    public static void MapRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/products", GetProducts);
        endpoints.MapDelete("/products/{id:guid}", DeleteProduct)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(400)
            .Produces<ErrorResponse>(404)
            .Produces<ErrorResponse>(409);
        endpoints.MapPost("/products", CreateProduct)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(400)
            .Produces<ErrorResponse>(409);
        endpoints.MapPut("/products", UpdateProduct)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(400)
            .Produces<ErrorResponse>(404);
    }

    private static ProductResponse[] GetProducts(ProductService products)
    {
        return Array.ConvertAll(products.GetProducts().ToArray(), ProductResponse.ToProductResponse);
    }

    private static IResult DeleteProduct(Guid id, ProductService products)
    {
        if (id == Guid.Empty)
            throw new BusinessInvalidInputException("Укажите идентификатор товара.");

        products.DeleteProduct(id);
        return Results.NoContent();
    }

    private static IResult CreateProduct(ProductCardRequest request, ProductService products)
    {
        request = request with { Article = request.Article?.Trim(), Name = request.Name?.Trim() };
        if (!RequestValidation.IsValid(request))
            throw new BusinessInvalidInputException("Укажите артикул и название товара.");

        products.RegisterProduct(request.Article!, request.Name!);
        return Results.NoContent();
    }

    private static IResult UpdateProduct(UpdateProductRequest request, ProductService products)
    {
        request = request with { Name = request.Name?.Trim() };
        if (request.Id == Guid.Empty || !RequestValidation.IsValid(request))
            throw new BusinessInvalidInputException("Укажите идентификатор и название товара.");

        products.UpdateProduct(request.Id, request.Name!);
        return Results.NoContent();
    }
}
