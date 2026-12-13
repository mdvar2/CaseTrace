namespace CaseTrace.Domain.Timeline;

/// <summary>Where a claim came from. Used later to weigh how much to trust it.</summary>
public enum PlacementSource
{
    HardEvidence,      // CCTV, forensic, digital or physical evidence
    WitnessStatement,  // what a witness says they saw
    SuspectStatement   // what the suspect says about themselves (an alibi)
}

/// <summary>
/// One claim: this suspect was at this location during this window.
/// A withdrawn placement stays on record but is ignored by every rule.
/// </summary>
public sealed record Placement(
    Guid Id,
    Guid SuspectId,
    Guid LocationId,
    TimeWindow When,
    PlacementSource Source,
    bool IsWithdrawn = false);
