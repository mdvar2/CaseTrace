using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CaseTrace.Api.Auth;

/// <summary>Settings for the access tokens the API issues and accepts.</summary>
public sealed class JwtOptions
{
    public const string Issuer = "casetrace-api";
    public const string Audience = "casetrace-web";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    public required SymmetricSecurityKey SigningKey { get; init; }

    /// <summary>
    /// Reads Jwt:SigningKey (user secrets locally, the Jwt__SigningKey environment variable when deployed).
    /// The API refuses to start without a key of at least 32 characters (256 bits for HMAC-SHA256).
    /// </summary>
    public static JwtOptions Load(IConfiguration configuration)
    {
        var key = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            throw new InvalidOperationException("Jwt:SigningKey must be set and at least 32 characters long.");

        return new JwtOptions { SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)) };
    }

    public TokenValidationParameters ValidationParameters => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = SigningKey,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1),
    };
}