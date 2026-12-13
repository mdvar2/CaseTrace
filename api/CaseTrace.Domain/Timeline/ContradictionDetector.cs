namespace CaseTrace.Domain.Timeline;

/// <summary>Two claims that cannot both be true.</summary>
public sealed record Contradiction(Placement First, Placement Second);

public static class ContradictionDetector
{
    /// <summary>
    /// Finds every pair of placements where the same suspect is at two different
    /// locations at overlapping times. Each pair is reported once.
    /// </summary>
    public static IReadOnlyList<Contradiction> Find(IEnumerable<Placement> placements)
    {
        var results = new List<Contradiction>();

        var bySuspect = placements
            .Where(p => !p.IsWithdrawn)
            .GroupBy(p => p.SuspectId);

        foreach (var group in bySuspect)
        {
            // Sorted by id so the same input always gives the same output order.
            var list = group.OrderBy(p => p.Id).ToList();

            // j starts after i, so each pair is checked once: (A,B) but never (B,A).
            for (var i = 0; i < list.Count; i++)
            {
                for (var j = i + 1; j < list.Count; j++)
                {
                    var a = list[i];
                    var b = list[j];

                    if (a.LocationId != b.LocationId && a.When.Overlaps(b.When))
                        results.Add(new Contradiction(a, b));
                }
            }
        }

        return results;
    }
}
