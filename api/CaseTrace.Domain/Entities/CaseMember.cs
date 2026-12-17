namespace CaseTrace.Domain.Entities;

public static class CaseRoles
{
    /// <summary>The person who opened the case. The only role for now; Contributor and Viewer come next.</summary>
    public const string Lead = "Lead";
}

/// <summary>Who may see and work on a case. Roles belong to the case, not the user.</summary>
public class CaseMember
{
    public Guid CaseId { get; set; }
    public Guid UserId { get; set; }
    public required string Role { get; set; }
}