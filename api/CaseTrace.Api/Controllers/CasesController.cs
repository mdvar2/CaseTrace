using CaseTrace.Api.Auth;
using CaseTrace.Api.DTOs;
using CaseTrace.Domain.Analysis;
using CaseTrace.Domain.Entities;
using CaseTrace.Domain.Timeline;
using CaseTrace.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CaseTrace.Api.Controllers;

[ApiController]
[Route("api/v1/cases")]
[Authorize]
[ServiceFilter(typeof(CaseMemberFilter))]
public sealed class CasesController(CaseTraceDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CaseSummaryDto>>> List()
    {
        // Only the cases this user is a member of.
        var userId = User.GetUserId();
        var cases = await db.Cases.AsNoTracking()
            .Where(c => db.CaseMembers.Any(m => m.CaseId == c.Id && m.UserId == userId))
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync();
        return cases.Select(c => c.ToDto()).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<CaseSummaryDto>> Create(CreateCaseRequest request)
    {
        var entity = new Case
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Summary = request.Summary?.Trim(),
            CreatedAtUtc = clock.GetUtcNow(),
        };
        db.Cases.Add(entity);
        // Whoever opens a case leads it.
        db.CaseMembers.Add(new CaseMember { CaseId = entity.Id, UserId = User.GetUserId(), Role = CaseRoles.Lead });
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { caseId = entity.Id }, entity.ToDto());
    }

    [HttpGet("{caseId:guid}")]
    public async Task<ActionResult<CaseDetailsDto>> Get(Guid caseId)
    {
        var entity = await db.Cases.AsNoTracking().FirstOrDefaultAsync(c => c.Id == caseId);
        if (entity is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Case not found.");

        var suspects = await db.Suspects.AsNoTracking()
            .Where(s => s.CaseId == caseId).OrderBy(s => s.Name).ToListAsync();
        var locations = await db.Locations.AsNoTracking()
            .Where(l => l.CaseId == caseId).OrderBy(l => l.Name).ToListAsync();
        var evidence = await db.Evidence.AsNoTracking()
            .Where(e => e.CaseId == caseId).OrderBy(e => e.RecordedAtUtc).ToListAsync();
        var evidenceIds = evidence.Select(e => e.Id).ToList();
        var links = await db.EvidenceLinks.AsNoTracking()
            .Where(l => evidenceIds.Contains(l.EvidenceId)).ToListAsync();
        var placements = await db.Placements.AsNoTracking()
            .Where(p => p.CaseId == caseId).OrderBy(p => p.StartUtc).ToListAsync();

        var linksByEvidence = links.ToLookup(l => l.EvidenceId);

        return new CaseDetailsDto(
            entity.ToDto(),
            suspects.Select(s => s.ToDto()).ToList(),
            locations.Select(l => l.ToDto()).ToList(),
            evidence.Select(e => e.ToDto(linksByEvidence[e.Id])).ToList(),
            placements.Select(p => p.ToDto()).ToList());
    }

    /// <summary>Deletes a whole case and everything in it (for duplicates and test cases).</summary>
    [HttpDelete("{caseId:guid}")]
    public async Task<IActionResult> Delete(Guid caseId)
    {
        var entity = await db.Cases.FirstOrDefaultAsync(c => c.Id == caseId);
        if (entity is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Case not found.");

        // The database cascades the delete to suspects, locations, evidence, links and placements.
        db.Cases.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Contradictions in the timeline and every suspect's explained score.</summary>
    [HttpGet("{caseId:guid}/analysis")]
    public async Task<ActionResult<CaseAnalysisDto>> Analysis(Guid caseId)
    {
        if (!await db.Cases.AnyAsync(c => c.Id == caseId))
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Case not found.");

        var suspects = await db.Suspects.AsNoTracking().Where(s => s.CaseId == caseId).ToListAsync();
        var evidence = await db.Evidence.AsNoTracking().Where(e => e.CaseId == caseId).ToListAsync();
        var evidenceIds = evidence.Select(e => e.Id).ToList();
        var links = await db.EvidenceLinks.AsNoTracking()
            .Where(l => evidenceIds.Contains(l.EvidenceId)).ToListAsync();
        var placements = await db.Placements.AsNoTracking().Where(p => p.CaseId == caseId).ToListAsync();
        var locationNames = await db.Locations.AsNoTracking()
            .Where(l => l.CaseId == caseId).ToDictionaryAsync(l => l.Id, l => l.Name);
        var suspectNames = suspects.ToDictionary(s => s.Id, s => s.Name);

        var analysis = CaseAnalyzer.Analyze(suspects, evidence, links, placements);

        ContradictionSideDto Side(Placement p) => new(
            p.Id, locationNames.GetValueOrDefault(p.LocationId, "Unknown location"),
            p.When.Start, p.When.End, p.Source);

        var contradictions = analysis.Contradictions
            .Select(c => new ContradictionDto(
                c.First.SuspectId, suspectNames[c.First.SuspectId], Side(c.First), Side(c.Second)))
            .ToList();

        var scores = analysis.Scores
            .Select(s => new SuspectScoreDto(
                s.SuspectId, suspectNames[s.SuspectId], s.Total, s.Rank,
                s.Reasons.Select(r => new ScoreReasonDto(r.Points, r.Explanation)).ToList()))
            .ToList();

        return new CaseAnalysisDto(contradictions, scores);
    }
}