using CaseTrace.Domain.Timeline;

namespace CaseTrace.Tests.Domain;

public class ContradictionDetectorTests
{
    private static readonly TimeSpan Sast = TimeSpan.FromHours(2);
    private static DateTimeOffset At(int hour, int minute = 0) =>
        new(2026, 12, 5, hour, minute, 0, Sast);

    private static readonly Guid Thabo = Guid.NewGuid();
    private static readonly Guid Lerato = Guid.NewGuid();

    private static readonly Guid Tavern = Guid.NewGuid();
    private static readonly Guid Garage = Guid.NewGuid();
    private static readonly Guid Church = Guid.NewGuid();

    private static Placement Place(
        Guid suspect, Guid location, int fromHour, int fromMinute, int toHour, int toMinute,
        PlacementSource source = PlacementSource.HardEvidence, bool withdrawn = false) =>
        new(Guid.NewGuid(), suspect, location,
            new TimeWindow(At(fromHour, fromMinute), At(toHour, toMinute)),
            source, withdrawn);

    [Fact]
    public void Alibi_contradicted_by_cctv_is_flagged()
    {
        var alibi = Place(Thabo, Tavern, 20, 0, 22, 0, PlacementSource.SuspectStatement);
        var cctv = Place(Thabo, Garage, 21, 15, 21, 20, PlacementSource.HardEvidence);

        var found = ContradictionDetector.Find([alibi, cctv]);

        var contradiction = Assert.Single(found);
        Assert.Contains(alibi, new[] { contradiction.First, contradiction.Second });
        Assert.Contains(cctv, new[] { contradiction.First, contradiction.Second });
    }

    [Fact]
    public void Same_place_at_the_same_time_is_not_a_contradiction()
    {
        var statement = Place(Thabo, Tavern, 20, 0, 22, 0, PlacementSource.WitnessStatement);
        var cctv = Place(Thabo, Tavern, 21, 0, 21, 30);

        Assert.Empty(ContradictionDetector.Find([statement, cctv]));
    }

    [Fact]
    public void Different_places_at_touching_times_is_not_a_contradiction()
    {
        // Left the tavern at 21:00, arrived at the garage at 21:00. See decision 0001.
        var tavern = Place(Thabo, Tavern, 20, 0, 21, 0);
        var garage = Place(Thabo, Garage, 21, 0, 22, 0);

        Assert.Empty(ContradictionDetector.Find([tavern, garage]));
    }

    [Fact]
    public void Different_suspects_never_contradict_each_other()
    {
        var thabo = Place(Thabo, Tavern, 20, 0, 22, 0);
        var lerato = Place(Lerato, Garage, 21, 0, 21, 30);

        Assert.Empty(ContradictionDetector.Find([thabo, lerato]));
    }

    [Fact]
    public void Withdrawn_placements_are_ignored()
    {
        var alibi = Place(Thabo, Tavern, 20, 0, 22, 0, PlacementSource.SuspectStatement);
        var withdrawnCctv = Place(Thabo, Garage, 21, 15, 21, 20, withdrawn: true);

        Assert.Empty(ContradictionDetector.Find([alibi, withdrawnCctv]));
    }

    [Fact]
    public void Each_conflicting_pair_is_reported_exactly_once()
    {
        // Three places at overlapping times: three pairs, never six.
        var tavern = Place(Thabo, Tavern, 20, 0, 22, 0);
        var garage = Place(Thabo, Garage, 21, 0, 21, 30);
        var church = Place(Thabo, Church, 21, 10, 21, 20);

        var found = ContradictionDetector.Find([tavern, garage, church]);

        Assert.Equal(3, found.Count);
        var pairs = found
            .Select(c => new[] { c.First.Id, c.Second.Id }.Order().ToArray())
            .Select(p => (p[0], p[1]))
            .ToList();
        Assert.Equal(3, pairs.Distinct().Count());
    }
}
