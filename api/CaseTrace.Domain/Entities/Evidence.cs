using CaseTrace.Domain.Scoring;

namespace CaseTrace.Domain.Entities;

/// <summary>
/// Anything recorded in a case: CCTV, forensic, digital, physical, a witness statement
/// (its text goes in Details) or a behavioural observation.
/// </summary>
public class Evidence
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public EvidenceKind Kind { get; set; }
    public required string Label { get; set; }
    public string? Details { get; set; }
    public bool IsWithdrawn { get; set; }
    public DateTimeOffset RecordedAtUtc { get; set; }
}
