using BG.BegunOk.Customers.Bll.Services;
using BG.BegunOk.Customers.Api.Dto.Addresses;
using System.Security.Claims;
using BG.BegunOk.Customers.Bll;

namespace BG.BegunOk.Customers.Api.Controllers;

public static class AddressesController
{
    public static void MapAddressesController(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customers/addresses").RequireAuthorization();
        group.MapGet("", ListAsync);
        group.MapPost("", AddAsync);
        group.MapDelete("", RemoveAsync);
    }

    private static async Task<IResult> ListAsync(ClaimsPrincipal user, AddressService addresses,
        CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        return Results.Ok(await addresses.ListAddressesAsync(id, cancellationToken));
    }

    private static async Task<IResult> AddAsync(AddressRequest request, ClaimsPrincipal user,
        AddressService addresses, CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        var address = await addresses.AddAddressAsync(id, request.Address, cancellationToken);
        if (address is null)
            return Results.BadRequest(new { message = "Укажите адрес доставки длиной от 5 до 240 символов." });
        return Results.Ok(new { address });
    }

    private static async Task<IResult> RemoveAsync(string address, ClaimsPrincipal user,
        AddressService addresses, CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        await addresses.RemoveAddressAsync(id, address, cancellationToken);
        return Results.NoContent();
    }

    private static bool TryCustomerId(ClaimsPrincipal user, out Guid id) =>
        Guid.TryParse(user.FindFirstValue("sub"), out id) && user.HasClaim("account_type", "customer");

}
