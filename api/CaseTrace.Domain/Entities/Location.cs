namespace CaseTrace.Domain.Entities;

/// <summary>A place in one case. Placements point here by id, never by typed text (decision 0002).</summary>
public class Location
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public required string Name { get; set; }
}
