using CaseTrace.Domain.Entities;
using CaseTrace.Domain.Scoring;
using CaseTrace.Domain.Timeline;

namespace CaseTrace.Domain.Analysis;

public sealed record CaseAnalysis(
    IReadOnlyList<Contradiction> Contradictions,
    IReadOnlyList<SuspectScore> Scores);

/// <summary>
/// Turns what is stored (entities) into what the rules work on (placements and links),
/// then runs the contradiction detector and the scorer.
/// </summary>
public static class CaseAnalyzer
{
    public static CaseAnalysis Analyze(
        IEnumerable<Suspect> suspects,
        IEnumerable<Evidence> evidence,
        IEnumerable<EvidenceLinkEntity> links,
        IEnumerable<PlacementEntity> placements)
    {
        var evidenceById = evidence.ToDictionary(e => e.Id);

        var domainLinks = links
            .Where(link => evidenceById.ContainsKey(link.EvidenceId))
            .Select(link =>
            {
                var item = evidenceById[link.EvidenceId];
                return new EvidenceLink(item.Id, link.SuspectId, item.Kind, link.Type, item.Label, item.IsWithdrawn);
            })
            .ToList();

        // A placement is withdrawn if it was withdrawn itself, or if the evidence it came from was.
        var domainPlacements = placements
            .Select(p => new Placement(
                p.Id, p.SuspectId, p.LocationId,
                new TimeWindow(p.StartUtc, p.EndUtc),
                p.Source,
                p.IsWithdrawn || IsFromWithdrawnEvidence(p, evidenceById)))
            .ToList();

        var contradictions = ContradictionDetector.Find(domainPlacements);
        var scores = SuspectScorer.Score(suspects.Select(s => s.Id), domainLinks, contradictions);

        return new CaseAnalysis(contradictions, scores);
    }

    private static bool IsFromWithdrawnEvidence(PlacementEntity placement, Dictionary<Guid, Evidence> evidenceById) =>
        placement.EvidenceId is Guid id
        && evidenceById.TryGetValue(id, out var source)
        && source.IsWithdrawn;
}
