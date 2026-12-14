using CaseTrace.Domain.Analysis;
using CaseTrace.Domain.Entities;
using CaseTrace.Domain.Scoring;
using CaseTrace.Domain.Timeline;

namespace CaseTrace.Tests.Domain;

public class CaseAnalyzerTests
{
    private static readonly TimeSpan Sast = TimeSpan.FromHours(2);
    private static DateTimeOffset At(int hour, int minute = 0) =>
        new(2026, 12, 5, hour, minute, 0, Sast);

    private static readonly Guid CaseId = Guid.NewGuid();

    private sealed record StoredCase(
        List<Suspect> Suspects, List<Evidence> Evidence,
        List<EvidenceLinkEntity> Links, List<PlacementEntity> Placements, Suspect Thabo);

    private static StoredCase ThaboLiedAboutTheTavern()
    {
        var thabo = new Suspect { Id = Guid.NewGuid(), CaseId = CaseId, Name = "Thabo" };
        var tavern = Guid.NewGuid();
        var garage = Guid.NewGuid();

        var cctv = new Evidence
        {
            Id = Guid.NewGuid(), CaseId = CaseId, Kind = EvidenceKind.Cctv,
            Label = "CCTV: Thabo at the garage at 21:15",
        };

        var links = new List<EvidenceLinkEntity>
        {
            new() { Id = Guid.NewGuid(), EvidenceId = cctv.Id, SuspectId = thabo.Id, Type = LinkType.Implicates },
        };

        var placements = new List<PlacementEntity>
        {
            // Thabo's own alibi.
            new()
            {
                Id = Guid.NewGuid(), CaseId = CaseId, SuspectId = thabo.Id, LocationId = tavern,
                StartUtc = At(20).ToUniversalTime(), EndUtc = At(22).ToUniversalTime(),
                Source = PlacementSource.SuspectStatement,
            },
            // What the CCTV shows. It points back to the CCTV evidence.
            new()
            {
                Id = Guid.NewGuid(), CaseId = CaseId, SuspectId = thabo.Id, LocationId = garage,
                StartUtc = At(21, 15).ToUniversalTime(), EndUtc = At(21, 20).ToUniversalTime(),
                Source = PlacementSource.HardEvidence, EvidenceId = cctv.Id,
            },
        };

        return new([thabo], [cctv], links, placements, thabo);
    }

    [Fact]
    public void Stored_case_gives_contradiction_and_explained_score()
    {
        var c = ThaboLiedAboutTheTavern();

        var analysis = CaseAnalyzer.Analyze(c.Suspects, c.Evidence, c.Links, c.Placements);

        // CCTV implicates (+4) and breaks his alibi (+5) = 9
        Assert.Single(analysis.Contradictions);
        Assert.Equal(9, analysis.Scores.Single().Total);
    }

    [Fact]
    public void Withdrawing_evidence_also_withdraws_the_placements_that_came_from_it()
    {
        var c = ThaboLiedAboutTheTavern();
        c.Evidence[0].IsWithdrawn = true;

        var analysis = CaseAnalyzer.Analyze(c.Suspects, c.Evidence, c.Links, c.Placements);

        // The CCTV is gone, so his alibi is no longer contradicted and nothing implicates him.
        Assert.Empty(analysis.Contradictions);
        Assert.Equal(0, analysis.Scores.Single().Total);
    }
}
