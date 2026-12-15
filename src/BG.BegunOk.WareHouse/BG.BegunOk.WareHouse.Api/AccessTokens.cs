using Microsoft.IdentityModel.Tokens;

internal sealed class AccessTokens(IConfiguration configuration)
{
    private const string Issuer = "BG.BegunOk.Auth";
    private const string Audience = "BG.BegunOk.Orders.Api";
    private readonly SymmetricSecurityKey key = ReadKey(configuration);

    public TokenValidationParameters Validation
    {
        get
        {
            return new TokenValidationParameters
            {
                ValidIssuer = Issuer,
                ValidAudience = Audience,
                IssuerSigningKey = key,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(15)
            };
        }
    }

    private static SymmetricSecurityKey ReadKey(IConfiguration configuration)
    {
        var encoded = configuration["Auth:SigningKey"]
            ?? throw new InvalidOperationException("Set Auth__SigningKey to a base64-encoded random key.");
        var bytes = Convert.FromBase64String(encoded);
        if (bytes.Length < 32)
            throw new InvalidOperationException("Auth__SigningKey must contain at least 32 bytes.");
        return new SymmetricSecurityKey(bytes);
    }
}
