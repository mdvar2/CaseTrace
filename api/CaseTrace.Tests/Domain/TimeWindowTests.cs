using CaseTrace.Domain.Timeline;

namespace CaseTrace.Tests.Domain;

public class TimeWindowTests
{
    // All test times are South African (UTC+02:00), as a user would enter them.
    private static readonly TimeSpan Sast = TimeSpan.FromHours(2);
    private static DateTimeOffset At(int hour, int minute = 0) =>
        new(2026, 12, 5, hour, minute, 0, Sast);

    [Fact]
    public void Windows_that_share_time_overlap()
    {
        var tavern = new TimeWindow(At(20), At(22));
        var cctv = new TimeWindow(At(21, 15), At(21, 20));

        Assert.True(tavern.Overlaps(cctv));
        Assert.True(cctv.Overlaps(tavern));
    }

    [Fact]
    public void Windows_that_only_touch_do_not_overlap()
    {
        // Leaving one place at 21:00 and arriving at another at 21:00 is not a contradiction.
        var first = new TimeWindow(At(20), At(21));
        var second = new TimeWindow(At(21), At(22));

        Assert.False(first.Overlaps(second));
    }

    [Fact]
    public void Same_moment_in_different_offsets_is_treated_as_equal()
    {
        var sast = new TimeWindow(At(20), At(21));
        var utc = new TimeWindow(At(20).ToUniversalTime(), At(21).ToUniversalTime());

        Assert.Equal(sast, utc);
    }

    [Fact]
    public void End_must_be_after_start()
    {
        Assert.Throws<ArgumentException>(() => new TimeWindow(At(21), At(20)));
        Assert.Throws<ArgumentException>(() => new TimeWindow(At(21), At(21)));
    }
}
