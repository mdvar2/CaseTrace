using System.ComponentModel.DataAnnotations;
using CaseTrace.Domain.Entities;
using CaseTrace.Domain.Scoring;
using CaseTrace.Domain.Timeline;

namespace CaseTrace.Api.DTOs;

// ===== Requests =====

public sealed record CreateCaseRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(4000)] string? Summary);

public sealed record CreateSuspectRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(2000)] string? Description);

public sealed record CreateLocationRequest(
    [Required, MaxLength(200)] string Name);

public sealed record RenameRequest([Required, MaxLength(200)] string Name);

public sealed record CreateEvidenceRequest(
    [Required] EvidenceKind? Kind,
    [Required, MaxLength(200)] string Label,
    [MaxLength(4000)] string? Details);

public sealed record CreateLinkRequest(
    [Required] Guid? SuspectId,
    [Required] LinkType? Type);

public sealed record CreatePlacementRequest(
    [Required] Guid? SuspectId,
    [Required] Guid? LocationId,
    [Required] DateTimeOffset? Start,
    [Required] DateTimeOffset? End,
    [Required] PlacementSource? Source,
    Guid? EvidenceId,
    [MaxLength(1000)] string? Note);

// ===== Responses =====

public sealed record CaseSummaryDto(Guid Id, string Title, string? Summary, DateTimeOffset CreatedAtUtc);
public sealed record SuspectDto(Guid Id, string Name, string? Description);
public sealed record LocationDto(Guid Id, string Name);
public sealed record EvidenceLinkDto(Guid Id, Guid SuspectId, LinkType Type);
public sealed record EvidenceDto(
    Guid Id, EvidenceKind Kind, string Label, string? Details, bool IsWithdrawn,
    DateTimeOffset RecordedAtUtc, IReadOnlyList<EvidenceLinkDto> Links);
public sealed record PlacementDto(
    Guid Id, Guid SuspectId, Guid LocationId, DateTimeOffset StartUtc, DateTimeOffset EndUtc,
    PlacementSource Source, Guid? EvidenceId, string? Note, bool IsWithdrawn);
public sealed record CaseDetailsDto(
    CaseSummaryDto Case, IReadOnlyList<SuspectDto> Suspects, IReadOnlyList<LocationDto> Locations,
    IReadOnlyList<EvidenceDto> Evidence, IReadOnlyList<PlacementDto> Placements);

public sealed record ContradictionSideDto(
    Guid PlacementId, string LocationName, DateTimeOffset StartUtc, DateTimeOffset EndUtc, PlacementSource Source);
public sealed record ContradictionDto(
    Guid SuspectId, string SuspectName, ContradictionSideDto First, ContradictionSideDto Second);
public sealed record ScoreReasonDto(int Points, string Explanation);
public sealed record SuspectScoreDto(
    Guid SuspectId, string SuspectName, int Total, int Rank, IReadOnlyList<ScoreReasonDto> Reasons);
public sealed record CaseAnalysisDto(
    IReadOnlyList<ContradictionDto> Contradictions, IReadOnlyList<SuspectScoreDto> Scores);

// ===== Mapping: entity to DTO =====

public static class DtoMapping
{
    public static CaseSummaryDto ToDto(this Case c) => new(c.Id, c.Title, c.Summary, c.CreatedAtUtc);
    public static SuspectDto ToDto(this Suspect s) => new(s.Id, s.Name, s.Description);
    public static LocationDto ToDto(this Location l) => new(l.Id, l.Name);
    public static EvidenceLinkDto ToDto(this EvidenceLinkEntity l) => new(l.Id, l.SuspectId, l.Type);
    public static EvidenceDto ToDto(this Evidence e, IEnumerable<EvidenceLinkEntity> links) =>
        new(e.Id, e.Kind, e.Label, e.Details, e.IsWithdrawn, e.RecordedAtUtc, links.Select(l => l.ToDto()).ToList());
    public static PlacementDto ToDto(this PlacementEntity p) =>
        new(p.Id, p.SuspectId, p.LocationId, p.StartUtc, p.EndUtc, p.Source, p.EvidenceId, p.Note, p.IsWithdrawn);
}
