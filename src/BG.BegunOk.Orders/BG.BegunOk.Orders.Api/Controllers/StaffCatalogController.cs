using System.ComponentModel.DataAnnotations;
using BG.BegunOk.Orders.Api.Dto.StaffCatalog;
using BG.BegunOk.Orders.Bll;
using BG.BegunOk.Orders.Bll.Models;
using BG.BegunOk.Orders.Bll.Services;

namespace BG.BegunOk.Orders.Api.Controllers;

/// <summary>
/// Предоставляет сотрудникам управление покупательским каталогом.
/// </summary>
public static class StaffCatalogController
{
    public static void MapStaffCatalogController(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/staff/catalog/products").RequireAuthorization("orders.catalog.manage");
        group.MapGet("", GetProducts);
        group.MapPost("", CreateProduct).Produces<StaffProductResponse>(StatusCodes.Status201Created);
        group.MapPut("/{id}", UpdateProduct).Produces(StatusCodes.Status204NoContent);
        group.MapDelete("/{id}", DeleteProduct).Produces(StatusCodes.Status204NoContent);
    }

    private static async Task<StaffProductResponse[]> GetProducts(CatalogService service, CancellationToken cancellationToken)
    {
        return Array.ConvertAll(await service.GetProductsAsync(cancellationToken), StaffProductResponse.From);
    }

    private static async Task<IResult> CreateProduct(CreateProductRequest request, CatalogService service,
        CancellationToken cancellationToken)
    {
        request = request with { Article = request.Article?.Trim()!, Name = request.Name?.Trim()!,
            Category = request.Category?.Trim()!, Size = request.Size?.Trim()! };
        Validate(request);
        var product = await service.CreateAsync(request.Article,
            new ProductDetails(request.Name, request.Category, request.Size, request.Price), cancellationToken);
        return Results.Json(StaffProductResponse.From(product), statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> UpdateProduct(string id, UpdateProductRequest request, CatalogService service,
        CancellationToken cancellationToken)
    {
        request = request with { Name = request.Name?.Trim()!, Category = request.Category?.Trim()!,
            Size = request.Size?.Trim()! };
        ValidateRevision(request.Revision);
        Validate(request);
        await service.UpdateAsync(id, request.Revision,
            new ProductDetails(request.Name, request.Category, request.Size, request.Price), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteProduct(string id, long revision, CatalogService service,
        CancellationToken cancellationToken)
    {
        ValidateRevision(revision);
        await service.DeleteAsync(id, revision, cancellationToken);
        return Results.NoContent();
    }

    private static void Validate(object request)
    {
        if (!Validator.TryValidateObject(request, new ValidationContext(request), null, validateAllProperties: true))
            throw new BusinessInvalidInputException("Проверьте поля карточки и цену от 1 до 1 000 000 ₽.");
    }

    private static void ValidateRevision(long revision)
    {
        if (revision <= 0)
            throw new BusinessInvalidInputException("Укажите версию карточки.");
    }
}
