using CaseTrace.Domain.Timeline;

namespace CaseTrace.Domain.Entities;

/// <summary>
/// "This suspect was at this location from StartUtc to EndUtc", according to one source.
/// A suspect's alibi is a placement with Source = SuspectStatement.
/// </summary>
public class PlacementEntity
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public Guid SuspectId { get; set; }
    public Guid LocationId { get; set; }
    public DateTimeOffset StartUtc { get; set; }
    public DateTimeOffset EndUtc { get; set; }
    public PlacementSource Source { get; set; }
    public Guid? EvidenceId { get; set; }
    public string? Note { get; set; }
    public bool IsWithdrawn { get; set; }
}
