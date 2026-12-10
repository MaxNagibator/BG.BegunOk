using BG.BegunOk.Auth.Business;

namespace BG.BegunOk.Auth.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth").RequireRateLimiting("credentials");
        group.MapPost("/register", RegisterAsync);
        group.MapPost("/login", LoginAsync);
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

    private static async Task<IResult> LoginAsync(Credentials request, AccountService accounts, AccessTokens tokens,
        CancellationToken cancellationToken)
    {
        var account = await accounts.AuthenticateAsync(request.Email, request.Password, cancellationToken);
        return account is null
            ? Results.Json(new { message = "Неверный email или пароль." }, statusCode: 401)
            : SignedIn(account, tokens);
    }

    private static IResult SignedIn(Account account, AccessTokens tokens)
    {
        var expiresAt = DateTime.UtcNow.AddHours(1);
        return Results.Ok(new
        {
            accessToken = tokens.Issue(account, expiresAt), expiresAt,
            account.Email, account.AccountType, account.Permissions
        });
    }

    private sealed record Credentials(string? Email, string? Password);
}
