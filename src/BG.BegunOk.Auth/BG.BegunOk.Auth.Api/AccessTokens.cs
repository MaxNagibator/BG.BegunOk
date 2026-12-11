using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BG.BegunOk.Auth.Business;
using Microsoft.IdentityModel.Tokens;

namespace BG.BegunOk.Auth.Api;

internal sealed class AccessTokens(IConfiguration configuration)
{
    private const string Issuer = "BG.BegunOk.Auth";
    private const string Audience = "BG.BegunOk.Orders.Api";
    private readonly SymmetricSecurityKey key = ReadKey(configuration);

    public TokenValidationParameters Validation => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(15)
    };

    public string Issue(Account account, DateTime expiresAt)
    {
        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
            new("account_type", account.AccountType)
        ];
        claims.AddRange(account.Permissions.Select(permission => new Claim("permission", permission)));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            Issuer, Audience, claims,
            expires: expiresAt, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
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
