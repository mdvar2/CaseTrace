namespace CaseTrace.Domain.Entities;

public class Suspect
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
}
