using CaseTrace.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CaseTrace.Api.Auth;

/// <summary>
/// Runs before every action with a {caseId} in its route. If the signed-in user is not a member of
/// that case, the action never runs and the answer is 404 "Case not found." - never 403, so a
/// stranger cannot even learn that the case exists. One rule, in one place, for every endpoint.
/// </summary>
public sealed class CaseMemberFilter(CaseTraceDbContext db, ProblemDetailsFactory problems) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.RouteData.Values.TryGetValue("caseId", out var raw)
            && Guid.TryParse(raw?.ToString(), out var caseId))
        {
            var userId = context.HttpContext.User.GetUserId();
            var isMember = await db.CaseMembers.AnyAsync(m => m.CaseId == caseId && m.UserId == userId);
            if (!isMember)
            {
                var problem = problems.CreateProblemDetails(
                    context.HttpContext, StatusCodes.Status404NotFound, title: "Case not found.");
                context.Result = new ObjectResult(problem)
                {
                    StatusCode = StatusCodes.Status404NotFound,
                    ContentTypes = { "application/problem+json" },
                };
                return;
            }
        }

        await next();
    }
}