using System.Security.Claims;
using BG.BegunOk.Customers.Api;

namespace BG.BegunOk.Customers.Api.Endpoints;

internal static class AddressEndpoints
{
    public static void MapAddressEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customers/addresses").RequireAuthorization();
        group.MapGet("", ListAsync);
        group.MapPost("", AddAsync);
        group.MapDelete("", RemoveAsync);
    }

    private static async Task<IResult> ListAsync(ClaimsPrincipal user, AddressRepository addresses,
        CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        return Results.Ok(await addresses.ListAddressesAsync(id, cancellationToken));
    }

    private static async Task<IResult> AddAsync(AddressRequest request, ClaimsPrincipal user,
        AddressRepository addresses, CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        var address = request.Address?.Trim();
        if (address is not { Length: >= 5 and <= 240 } || address.Any(char.IsControl))
            return Results.BadRequest(new { message = "Укажите адрес доставки длиной от 5 до 240 символов." });
        await addresses.AddAddressAsync(id, address, cancellationToken);
        return Results.Ok(new { address });
    }

    private static async Task<IResult> RemoveAsync(string address, ClaimsPrincipal user,
        AddressRepository addresses, CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        await addresses.RemoveAddressAsync(id, address, cancellationToken);
        return Results.NoContent();
    }

    private static bool TryCustomerId(ClaimsPrincipal user, out Guid id) =>
        Guid.TryParse(user.FindFirstValue("sub"), out id) && user.HasClaim("account_type", "customer");

    private sealed record AddressRequest(string? Address);
}
