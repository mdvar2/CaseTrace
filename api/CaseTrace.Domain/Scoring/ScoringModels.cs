namespace CaseTrace.Domain.Scoring;

public enum EvidenceKind
{
    Forensic,
    Cctv,
    Digital,
    Physical,
    WitnessStatement,
    Observation // behavioural: nervousness, a changing story. Subjective, so it weighs least.
}

public enum LinkType
{
    Implicates,
    Exonerates
}

/// <summary>A piece of evidence pointing towards (or away from) one suspect.</summary>
public sealed record EvidenceLink(
    Guid EvidenceId,
    Guid SuspectId,
    EvidenceKind Kind,
    LinkType Type,
    string Label,
    bool IsWithdrawn = false);

/// <summary>One line of explanation: how many points, and why.</summary>
public sealed record ScoreReason(int Points, string Explanation, IReadOnlyList<Guid> SourceIds);

/// <summary>A suspect's total, rank and every reason behind it. Total always equals the sum of Reasons.</summary>
public sealed record SuspectScore(Guid SuspectId, int Total, int Rank, IReadOnlyList<ScoreReason> Reasons);
