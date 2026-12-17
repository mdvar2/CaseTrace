namespace CaseTrace.Domain.Entities;

/// <summary>Someone who can sign in. Named AppUser because controllers already have a "User" property.</summary>
public class AppUser
{
    public Guid Id { get; set; }

    /// <summary>Stored trimmed and in lower case, so "Thabo@x.co" and "thabo@x.co" are one account.</summary>
    public required string Email { get; set; }

    /// <summary>Salted hash from ASP.NET Core's PasswordHasher. The password itself is never stored.</summary>
    public required string PasswordHash { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }
}