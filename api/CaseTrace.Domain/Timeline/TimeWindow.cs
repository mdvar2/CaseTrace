namespace CaseTrace.Domain.Timeline;

/// <summary>
/// A half-open period [Start, End). Stored in UTC; shown to users in South African time.
/// </summary>
public sealed record TimeWindow
{
    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }

    public TimeWindow(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start)
            throw new ArgumentException("End must be after start.", nameof(end));

        Start = start.ToUniversalTime();
        End = end.ToUniversalTime();
    }

    /// <summary>True when the two windows share any moment. Touching ends do not count.</summary>
    public bool Overlaps(TimeWindow other) => Start < other.End && other.Start < End;
}
