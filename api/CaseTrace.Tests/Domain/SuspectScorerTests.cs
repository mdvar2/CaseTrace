using CaseTrace.Domain.Scoring;
using CaseTrace.Domain.Timeline;

namespace CaseTrace.Tests.Domain;

public class SuspectScorerTests
{
    private static readonly TimeSpan Sast = TimeSpan.FromHours(2);
    private static DateTimeOffset At(int hour, int minute = 0) =>
        new(2026, 12, 5, hour, minute, 0, Sast);

    private static readonly Guid Thabo = Guid.NewGuid();
    private static readonly Guid Lerato = Guid.NewGuid();
    private static readonly Guid Sizwe = Guid.NewGuid();

    private static readonly Guid Tavern = Guid.NewGuid();
    private static readonly Guid Garage = Guid.NewGuid();

    private static EvidenceLink Link(
        Guid suspect, EvidenceKind kind, LinkType type, string label, bool withdrawn = false) =>
        new(Guid.NewGuid(), suspect, kind, type, label, withdrawn);

    private static Placement Place(
        Guid suspect, Guid location, int fromHour, int fromMinute, int toHour, int toMinute,
        PlacementSource source) =>
        new(Guid.NewGuid(), suspect, location,
            new TimeWindow(At(fromHour, fromMinute), At(toHour, toMinute)), source);

    private static SuspectScore For(IReadOnlyList<SuspectScore> scores, Guid suspect) =>
        scores.Single(s => s.SuspectId == suspect);

    private static (List<EvidenceLink> Links, IReadOnlyList<Contradiction> Contradictions) SampleCase()
    {
        var links = new List<EvidenceLink>
        {
            Link(Thabo, EvidenceKind.Cctv, LinkType.Implicates, "CCTV: Thabo at the garage at 21:15"),
            Link(Thabo, EvidenceKind.WitnessStatement, LinkType.Implicates, "Witness saw Thabo running"),
            Link(Thabo, EvidenceKind.Physical, LinkType.Exonerates, "Shoe print is not Thabo's size"),
            Link(Lerato, EvidenceKind.Observation, LinkType.Implicates, "Nervous when asked about the car"),
            Link(Lerato, EvidenceKind.Digital, LinkType.Exonerates, "Phone shows Lerato in Soweto"),
        };

        // Thabo says he was at the tavern 20:00-22:00; CCTV puts him at the garage at 21:15.
        var contradictions = ContradictionDetector.Find([
            Place(Thabo, Tavern, 20, 0, 22, 0, PlacementSource.SuspectStatement),
            Place(Thabo, Garage, 21, 15, 21, 20, PlacementSource.HardEvidence),
        ]);

        return (links, contradictions);
    }

    [Fact]
    public void Sample_case_matches_scores_worked_out_by_hand()
    {
        // Thabo:  CCTV implicates             +4
        //         Witness implicates          +2
        //         Shoe print exonerates       -3
        //         Alibi broken by CCTV        +5
        //         Total                        8
        // Lerato: Observation implicates      +1
        //         Phone exonerates            -3
        //         Total                       -2
        // Sizwe:  nothing linked               0
        // Ranking: Thabo (1), Sizwe (2), Lerato (3)
        var (links, contradictions) = SampleCase();

        var scores = SuspectScorer.Score([Thabo, Lerato, Sizwe], links, contradictions);

        Assert.Equal(8, For(scores, Thabo).Total);
        Assert.Equal(-2, For(scores, Lerato).Total);
        Assert.Equal(0, For(scores, Sizwe).Total);
        Assert.Equal(new[] { Thabo, Sizwe, Lerato }, scores.Select(s => s.SuspectId).ToArray());
        Assert.Equal(new[] { 1, 2, 3 }, scores.Select(s => s.Rank).ToArray());
    }

    [Fact]
    public void Every_total_equals_the_sum_of_its_reasons()
    {
        var (links, contradictions) = SampleCase();

        foreach (var score in SuspectScorer.Score([Thabo, Lerato, Sizwe], links, contradictions))
            Assert.Equal(score.Total, score.Reasons.Sum(r => r.Points));
    }

    [Fact]
    public void Withdrawing_evidence_changes_only_the_linked_suspect()
    {
        var (links, contradictions) = SampleCase();
        var before = SuspectScorer.Score([Thabo, Lerato, Sizwe], links, contradictions);

        var withShoePrintWithdrawn = links
            .Select(l => l.Label.StartsWith("Shoe print", StringComparison.Ordinal)
                ? l with { IsWithdrawn = true }
                : l)
            .ToList();
        var after = SuspectScorer.Score([Thabo, Lerato, Sizwe], withShoePrintWithdrawn, contradictions);

        Assert.Equal(11, For(after, Thabo).Total); // 8 + 3: the -3 is gone
        Assert.Equal(For(before, Lerato).Total, For(after, Lerato).Total);
        Assert.Equal(For(before, Sizwe).Total, For(after, Sizwe).Total);
        Assert.DoesNotContain(For(after, Thabo).Reasons, r => r.Explanation.Contains("Shoe print"));
    }

    [Fact]
    public void Observations_are_capped_so_hunches_cannot_outrank_hard_evidence()
    {
        var links = new List<EvidenceLink>();
        for (var i = 1; i <= 5; i++)
            links.Add(Link(Lerato, EvidenceKind.Observation, LinkType.Implicates, $"Observation {i}"));
        links.Add(Link(Thabo, EvidenceKind.Forensic, LinkType.Implicates, "Fingerprint on the safe"));

        var scores = SuspectScorer.Score([Thabo, Lerato], links, []);

        // Lerato: 5 x +1 = 5, capped at 3 (a -2 adjustment). Thabo: one fingerprint, +4.
        Assert.Equal(3, For(scores, Lerato).Total);
        Assert.Equal(4, For(scores, Thabo).Total);
        Assert.Equal(Thabo, scores[0].SuspectId);
        Assert.Contains(For(scores, Lerato).Reasons, r => r.Points == -2);
    }

    [Fact]
    public void Contradiction_without_the_suspects_own_statement_adds_no_points()
    {
        // A witness and CCTV disagree about where Thabo was. The witness may be wrong;
        // Thabo himself did not lie.
        var contradictions = ContradictionDetector.Find([
            Place(Thabo, Tavern, 20, 0, 22, 0, PlacementSource.WitnessStatement),
            Place(Thabo, Garage, 21, 15, 21, 20, PlacementSource.HardEvidence),
        ]);
        Assert.Single(contradictions);

        var score = For(SuspectScorer.Score([Thabo], [], contradictions), Thabo);

        Assert.Equal(0, score.Total);
    }

    [Fact]
    public void Alibi_broken_by_a_statement_scores_less_than_by_hard_evidence()
    {
        var contradictions = ContradictionDetector.Find([
            Place(Thabo, Tavern, 20, 0, 22, 0, PlacementSource.SuspectStatement),
            Place(Thabo, Garage, 21, 0, 21, 30, PlacementSource.WitnessStatement),
        ]);

        var score = For(SuspectScorer.Score([Thabo], [], contradictions), Thabo);

        Assert.Equal(2, score.Total);
    }

    [Fact]
    public void Equal_totals_share_a_rank()
    {
        var links = new[]
        {
            Link(Thabo, EvidenceKind.Cctv, LinkType.Implicates, "CCTV"),
            Link(Lerato, EvidenceKind.Forensic, LinkType.Implicates, "Fingerprint"),
        };

        var scores = SuspectScorer.Score([Thabo, Lerato, Sizwe], links, []);

        Assert.Equal(1, For(scores, Thabo).Rank);
        Assert.Equal(1, For(scores, Lerato).Rank);
        Assert.Equal(3, For(scores, Sizwe).Rank);
    }
}
