using CaseTrace.Domain.Timeline;

namespace CaseTrace.Domain.Scoring;

public static class SuspectScorer
{
    /// <summary>
    /// Scores every suspect from the evidence linked to them and from contradictions in
    /// their own account. Every point has a reason; withdrawn evidence is ignored.
    /// </summary>
    public static IReadOnlyList<SuspectScore> Score(
        IEnumerable<Guid> suspectIds,
        IEnumerable<EvidenceLink> links,
        IEnumerable<Contradiction> contradictions)
    {
        var activeLinks = links.Where(l => !l.IsWithdrawn).ToList();
        var contradictionList = contradictions.ToList();

        var unranked = suspectIds
            .Distinct()
            .Select(id =>
            {
                var reasons = new List<ScoreReason>();
                reasons.AddRange(EvidenceReasons(id, activeLinks));
                reasons.AddRange(ContradictionReasons(id, contradictionList));
                return (Id: id, Reasons: reasons, Total: reasons.Sum(r => r.Points));
            })
            .ToList();

        // Rank = 1 + how many suspects scored higher, so equal totals share a rank.
        return unranked
            .OrderByDescending(s => s.Total)
            .ThenBy(s => s.Id)
            .Select(s => new SuspectScore(
                s.Id, s.Total, 1 + unranked.Count(o => o.Total > s.Total), s.Reasons))
            .ToList();
    }

    private static IEnumerable<ScoreReason> EvidenceReasons(Guid suspectId, List<EvidenceLink> links)
    {
        var mine = links.Where(l => l.SuspectId == suspectId).ToList();

        foreach (var link in mine)
        {
            var verb = link.Type == LinkType.Implicates ? "implicates" : "exonerates";
            yield return new ScoreReason(
                ScoringRules.Points(link), $"{link.Label} ({link.Kind}, {verb})", [link.EvidenceId]);
        }

        // Observations are subjective, so together they can never move a score more than the cap.
        var observationTotal = mine
            .Where(l => l.Kind == EvidenceKind.Observation)
            .Sum(ScoringRules.Points);
        var capped = Math.Clamp(observationTotal, -ScoringRules.ObservationCap, ScoringRules.ObservationCap);

        if (capped != observationTotal)
            yield return new ScoreReason(
                capped - observationTotal,
                $"Observations are subjective, so their total is capped at +/-{ScoringRules.ObservationCap}",
                []);
    }

    private static IEnumerable<ScoreReason> ContradictionReasons(Guid suspectId, List<Contradiction> contradictions)
    {
        foreach (var c in contradictions.Where(c => c.First.SuspectId == suspectId))
        {
            var sources = new[] { c.First.Source, c.Second.Source };

            // Only the suspect's own account counts against them. If a witness and CCTV
            // disagree, the witness may be wrong, but the suspect did not lie.
            if (!sources.Contains(PlacementSource.SuspectStatement))
                continue;

            yield return sources.Contains(PlacementSource.HardEvidence)
                ? new ScoreReason(ScoringRules.AlibiBrokenByHardEvidence,
                    "Their own account is contradicted by hard evidence", [c.First.Id, c.Second.Id])
                : new ScoreReason(ScoringRules.AlibiBrokenByStatement,
                    "Their own account is contradicted by a statement", [c.First.Id, c.Second.Id]);
        }
    }
}
