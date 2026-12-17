using CaseTrace.Domain.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CaseTrace.Api.Auth;

/// <summary>Issues signed access tokens. The token carries only the user id (no email, no names: POPIA).</summary>
public sealed class TokenService(JwtOptions options, TimeProvider clock)
{
    private readonly JsonWebTokenHandler handler = new();

    public (string Token, DateTimeOffset ExpiresAtUtc) Create(AppUser user)
    {
        var now = clock.GetUtcNow();
        var expires = now + JwtOptions.Lifetime;

        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtOptions.Issuer,
            Audience = JwtOptions.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = user.Id.ToString() },
            SigningCredentials = new SigningCredentials(options.SigningKey, SecurityAlgorithms.HmacSha256),
        });

        return (token, expires);
    }
}