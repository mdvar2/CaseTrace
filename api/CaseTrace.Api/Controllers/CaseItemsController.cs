using CaseTrace.Api.Auth;
using CaseTrace.Api.DTOs;
using CaseTrace.Domain.Entities;
using CaseTrace.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CaseTrace.Api.Controllers;

/// <summary>Everything that lives inside one case: suspects, locations, evidence, links, placements.</summary>
[ApiController]
[Route("api/v1/cases/{caseId:guid}")]
[Authorize]
[ServiceFilter(typeof(CaseMemberFilter))]
public sealed class CaseItemsController(CaseTraceDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost("suspects")]
    public async Task<ActionResult<SuspectDto>> AddSuspect(Guid caseId, CreateSuspectRequest request)
    {
        if (!await CaseExists(caseId)) return NotFoundProblem("Case not found.");

        var suspect = new Suspect
        {
            Id = Guid.NewGuid(), CaseId = caseId,
            Name = request.Name.Trim(), Description = request.Description?.Trim(),
        };
        db.Suspects.Add(suspect);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, suspect.ToDto());
    }

    [HttpPost("locations")]
    public async Task<ActionResult<LocationDto>> AddLocation(Guid caseId, CreateLocationRequest request)
    {
        if (!await CaseExists(caseId)) return NotFoundProblem("Case not found.");

        var name = request.Name.Trim();
        var lower = name.ToLower();
        if (await db.Locations.AnyAsync(l => l.CaseId == caseId && l.Name.ToLower() == lower))
            return Problem(statusCode: StatusCodes.Status409Conflict,
                title: "A location with this name already exists in this case.");

        var location = new Location { Id = Guid.NewGuid(), CaseId = caseId, Name = name };
        db.Locations.Add(location);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, location.ToDto());
    }

    /// <summary>Locations and suspects are names on a list, not claims, so they may be renamed.</summary>
    [HttpPut("locations/{locationId:guid}")]
    public async Task<ActionResult<LocationDto>> RenameLocation(Guid caseId, Guid locationId, RenameRequest request)
    {
        var location = await db.Locations.FirstOrDefaultAsync(l => l.Id == locationId && l.CaseId == caseId);
        if (location is null) return NotFoundProblem("Location not found in this case.");

        var name = request.Name.Trim();
        var lower = name.ToLower();
        if (await db.Locations.AnyAsync(l => l.CaseId == caseId && l.Id != locationId && l.Name.ToLower() == lower))
            return Problem(statusCode: StatusCodes.Status409Conflict,
                title: "A location with this name already exists in this case.");

        location.Name = name;
        await db.SaveChangesAsync();
        return location.ToDto();
    }

    [HttpPut("suspects/{suspectId:guid}")]
    public async Task<ActionResult<SuspectDto>> RenameSuspect(Guid caseId, Guid suspectId, RenameRequest request)
    {
        var suspect = await db.Suspects.FirstOrDefaultAsync(s => s.Id == suspectId && s.CaseId == caseId);
        if (suspect is null) return NotFoundProblem("Suspect not found in this case.");

        suspect.Name = request.Name.Trim();
        await db.SaveChangesAsync();
        return suspect.ToDto();
    }

    [HttpPost("evidence")]
    public async Task<ActionResult<EvidenceDto>> AddEvidence(Guid caseId, CreateEvidenceRequest request)
    {
        if (!await CaseExists(caseId)) return NotFoundProblem("Case not found.");

        var evidence = new Evidence
        {
            Id = Guid.NewGuid(), CaseId = caseId, Kind = request.Kind!.Value,
            Label = request.Label.Trim(), Details = request.Details?.Trim(),
            RecordedAtUtc = clock.GetUtcNow(),
        };
        db.Evidence.Add(evidence);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, evidence.ToDto([]));
    }

    [HttpPost("evidence/{evidenceId:guid}/links")]
    public async Task<ActionResult<EvidenceLinkDto>> AddLink(Guid caseId, Guid evidenceId, CreateLinkRequest request)
    {
        if (!await db.Evidence.AnyAsync(e => e.Id == evidenceId && e.CaseId == caseId))
            return NotFoundProblem("Evidence not found in this case.");
        if (!await db.Suspects.AnyAsync(s => s.Id == request.SuspectId && s.CaseId == caseId))
            return NotFoundProblem("Suspect not found in this case.");
        if (await db.EvidenceLinks.AnyAsync(l => l.EvidenceId == evidenceId && l.SuspectId == request.SuspectId))
            return Problem(statusCode: StatusCodes.Status409Conflict,
                title: "This evidence is already linked to this suspect.");

        var link = new EvidenceLinkEntity
        {
            Id = Guid.NewGuid(), EvidenceId = evidenceId,
            SuspectId = request.SuspectId!.Value, Type = request.Type!.Value,
        };
        db.EvidenceLinks.Add(link);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, link.ToDto());
    }

    /// <summary>Withdrawn evidence stays on record, but every rule ignores it. Safe to call twice.</summary>
    [HttpPost("evidence/{evidenceId:guid}/withdraw")]
    public async Task<IActionResult> WithdrawEvidence(Guid caseId, Guid evidenceId)
    {
        var evidence = await db.Evidence.FirstOrDefaultAsync(e => e.Id == evidenceId && e.CaseId == caseId);
        if (evidence is null) return NotFoundProblem("Evidence not found in this case.");

        evidence.IsWithdrawn = true;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("placements")]
    public async Task<ActionResult<PlacementDto>> AddPlacement(Guid caseId, CreatePlacementRequest request)
    {
        if (!await CaseExists(caseId)) return NotFoundProblem("Case not found.");
        if (!await db.Suspects.AnyAsync(s => s.Id == request.SuspectId && s.CaseId == caseId))
            return NotFoundProblem("Suspect not found in this case.");
        if (!await db.Locations.AnyAsync(l => l.Id == request.LocationId && l.CaseId == caseId))
            return NotFoundProblem("Location not found in this case.");
        if (request.EvidenceId is Guid evidenceId
            && !await db.Evidence.AnyAsync(e => e.Id == evidenceId && e.CaseId == caseId))
            return NotFoundProblem("Evidence not found in this case.");

        var start = request.Start!.Value.ToUniversalTime();
        var end = request.End!.Value.ToUniversalTime();
        if (end <= start)
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "End must be after start.", detail: "Time windows are [start, end). See decision 0001.");

        if (await db.Placements.AnyAsync(p =>
                p.CaseId == caseId && p.SuspectId == request.SuspectId &&
                p.LocationId == request.LocationId && p.StartUtc == start && p.EndUtc == end &&
                p.Source == request.Source && p.EvidenceId == request.EvidenceId))
            return Problem(statusCode: StatusCodes.Status409Conflict,
                title: "This placement has already been recorded.");

        var placement = new PlacementEntity
        {
            Id = Guid.NewGuid(), CaseId = caseId,
            SuspectId = request.SuspectId!.Value, LocationId = request.LocationId!.Value,
            StartUtc = start, EndUtc = end, Source = request.Source!.Value,
            EvidenceId = request.EvidenceId, Note = request.Note?.Trim(),
        };
        db.Placements.Add(placement);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, placement.ToDto());
    }

    /// <summary>A wrong placement is withdrawn, not edited or deleted, so the record of what was claimed stays.</summary>
    [HttpPost("placements/{placementId:guid}/withdraw")]
    public async Task<IActionResult> WithdrawPlacement(Guid caseId, Guid placementId)
    {
        var placement = await db.Placements.FirstOrDefaultAsync(p => p.Id == placementId && p.CaseId == caseId);
        if (placement is null) return NotFoundProblem("Placement not found in this case.");

        placement.IsWithdrawn = true;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private Task<bool> CaseExists(Guid caseId) => db.Cases.AnyAsync(c => c.Id == caseId);

    private ObjectResult NotFoundProblem(string title) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: title);
}