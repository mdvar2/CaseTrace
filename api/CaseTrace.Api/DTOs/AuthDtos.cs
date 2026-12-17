using System.ComponentModel.DataAnnotations;

namespace CaseTrace.Api.DTOs;

public sealed record AuthRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password);

public sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAtUtc);