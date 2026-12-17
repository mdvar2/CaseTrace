using CaseTrace.Api.Auth;
using CaseTrace.Api.DTOs;
using CaseTrace.Domain.Entities;
using CaseTrace.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CaseTrace.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/auth")]
public sealed class AuthController(CaseTraceDbContext db, TokenService tokens, TimeProvider clock) : ControllerBase
{
    // ASP.NET Core's built-in hasher: salted PBKDF2. The password itself is never stored or logged.
    private static readonly PasswordHasher<AppUser> Hasher = new();

    [HttpPost("register")]
    public async Task<ActionResult<TokenResponse>> Register(AuthRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Problem(statusCode: StatusCodes.Status409Conflict,
                title: "An account with this email already exists.");

        var user = new AppUser { Id = Guid.NewGuid(), Email = email, PasswordHash = "", CreatedAtUtc = clock.GetUtcNow() };
        user.PasswordHash = Hasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, Issue(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login(AuthRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // The same answer for "no such email" and "wrong password", so nobody can probe which emails exist.
        if (user is null
            || Hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Email or password is incorrect.");

        return Issue(user);
    }

    private TokenResponse Issue(AppUser user)
    {
        var (token, expires) = tokens.Create(user);
        return new TokenResponse(token, expires);
    }
}