using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CaseTrace.Api.Auth;

public static class CurrentUser
{
    /// <summary>The signed-in user's id, from the token's "sub" claim.</summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("The token has no user id."));
}