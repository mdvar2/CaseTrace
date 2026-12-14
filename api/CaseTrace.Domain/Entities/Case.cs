namespace CaseTrace.Domain.Entities;

public class Case
{
    public Guid Id { get; set; }
    public required string Title { get; set; }
    public string? Summary { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}
