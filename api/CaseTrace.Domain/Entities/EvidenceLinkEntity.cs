using CaseTrace.Domain.Scoring;

namespace CaseTrace.Domain.Entities;

/// <summary>Evidence pointing towards (Implicates) or away from (Exonerates) one suspect.</summary>
public class EvidenceLinkEntity
{
    public Guid Id { get; set; }
    public Guid EvidenceId { get; set; }
    public Guid SuspectId { get; set; }
    public LinkType Type { get; set; }
}
