namespace CaseTrace.Domain.Scoring;

/// <summary>Every weight in one place. See decision 0003.</summary>
public static class ScoringRules
{
    public const int AlibiBrokenByHardEvidence = 5;
    public const int AlibiBrokenByStatement = 2;
    public const int ObservationCap = 3;

    public static int Weight(EvidenceKind kind) => kind switch
    {
        EvidenceKind.Forensic => 4,
        EvidenceKind.Cctv => 4,
        EvidenceKind.Digital => 3,
        EvidenceKind.Physical => 3,
        EvidenceKind.WitnessStatement => 2,
        EvidenceKind.Observation => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown evidence kind."),
    };

    public static int Points(EvidenceLink link) =>
        Weight(link.Kind) * (link.Type == LinkType.Implicates ? 1 : -1);
}
