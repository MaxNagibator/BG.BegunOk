using System.Security.Claims;
using BG.BegunOk.Auth.Business;

namespace BG.BegunOk.Auth.Api.Endpoints;

internal static class AddressEndpoints
{
    public static void MapAddressEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth/addresses").RequireAuthorization();
        group.MapGet("", ListAsync);
        group.MapPost("", AddAsync);
        group.MapDelete("", RemoveAsync);
    }

    private static async Task<IResult> ListAsync(ClaimsPrincipal user, IAccountRepository accounts,
        CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        return Results.Ok(await accounts.ListAddressesAsync(id, cancellationToken));
    }

    private static async Task<IResult> AddAsync(AddressRequest request, ClaimsPrincipal user,
        IAccountRepository accounts, CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        var address = request.Address?.Trim();
        if (address is not { Length: >= 5 and <= 240 } || address.Any(char.IsControl))
            return Results.BadRequest(new { message = "Укажите адрес доставки длиной от 5 до 240 символов." });
        return await accounts.AddAddressAsync(id, address, cancellationToken)
            ? Results.Ok(new { address }) : Results.NotFound();
    }

    private static async Task<IResult> RemoveAsync(string address, ClaimsPrincipal user,
        IAccountRepository accounts, CancellationToken cancellationToken)
    {
        if (!TryCustomerId(user, out var id))
            return Results.Forbid();
        await accounts.RemoveAddressAsync(id, address, cancellationToken);
        return Results.NoContent();
    }

    private static bool TryCustomerId(ClaimsPrincipal user, out Guid id) =>
        Guid.TryParse(user.FindFirstValue("sub"), out id) && user.HasClaim("account_type", Account.Customer);

    private sealed record AddressRequest(string? Address);
}
