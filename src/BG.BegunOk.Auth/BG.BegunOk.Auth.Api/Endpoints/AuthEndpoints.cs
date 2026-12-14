using System.Security.Claims;
using BG.BegunOk.Auth.Business;
using BG.BegunOk.Auth.Repo;

namespace BG.BegunOk.Auth.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth").RequireRateLimiting("credentials");
        group.MapPost("/register", RegisterAsync);
        group.MapPost("/login", LoginAsync);
        endpoints.MapGet("/api/auth/me", GetIdentityAsync).RequireAuthorization();
        endpoints.MapPut("/api/auth/profile", UpdateProfileAsync).RequireAuthorization();
    }

    private static async Task<IResult> RegisterAsync(Credentials request, AccountService accounts, AccessTokens tokens,
        CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterCustomerAsync(request.Email, request.Password, cancellationToken);
        if (result.Account is { } account)
            return SignedIn(account, tokens);

        return result.Error == AccountCreationError.EmailTaken
            ? Results.Conflict(new { message = "Аккаунт с таким email уже есть." })
            : Results.BadRequest(new { message = "Укажите email и пароль длиной от 8 до 128 символов." });
    }

    private static async Task<IResult> LoginAsync(LoginCredentials request, AccountService accounts, AccessTokens tokens,
        CancellationToken cancellationToken)
    {
        var account = await accounts.AuthenticateAsync(request.Login ?? request.Email, request.Password, cancellationToken);
        return account is null
            ? Results.Json(new { message = "Неверный логин, email или пароль." }, statusCode: 401)
            : SignedIn(account, tokens);
    }

    private static async Task<IResult> GetIdentityAsync(ClaimsPrincipal user,
        PostgresAccountRepository accounts, HttpContext context, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!Guid.TryParse(user.FindFirstValue("sub"), out var id))
            return Results.Unauthorized();

        var identity = await accounts.FindIdentityAsync(id, cancellationToken);
        return identity is null ? Results.Unauthorized() : Results.Ok(identity);
    }

    private static IResult SignedIn(Account account, AccessTokens tokens)
    {
        var expiresAt = DateTime.UtcNow.AddHours(1);
        return Results.Ok(new
        {
            accessToken = tokens.Issue(account, expiresAt), expiresAt,
            account.Email, account.Login, account.AccountType, account.Permissions, account.FullName
        });
    }

    private sealed record LoginCredentials(string? Login, string? Email, string? Password);

    private sealed record Credentials(string? Email, string? Password);

    private static async Task<IResult> UpdateProfileAsync(Profile request, ClaimsPrincipal user,
        IAccountRepository accounts, CancellationToken cancellationToken)
    {
        if (!user.HasClaim("account_type", Account.Customer) ||
            !Guid.TryParse(user.FindFirstValue("sub"), out var accountId))
            return Results.Forbid();

        var fullName = request.FullName?.Trim();
        if (fullName is not { Length: >= 2 and <= 160 } || fullName.Any(char.IsControl))
            return Results.BadRequest(new { message = "Укажите ФИО длиной от 2 до 160 символов." });

        return await accounts.UpdateFullNameAsync(accountId, fullName, cancellationToken)
            ? Results.Ok(new { fullName }) : Results.NotFound();
    }

    private sealed record Profile(string? FullName);
}
