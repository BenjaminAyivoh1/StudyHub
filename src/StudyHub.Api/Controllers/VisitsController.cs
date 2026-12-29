using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyHub.Api.Contracts;
using StudyHub.Api.Services;

namespace StudyHub.Api.Controllers;

// Open to everyone, including people who aren't logged in. Records a count, nothing about the visitor.
[ApiController]
[AllowAnonymous]
[Route("api/visits")]
public class VisitsController(IVisitService visits) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Record(VisitRequest request, CancellationToken ct)
    {
        await visits.RecordAsync(request, DateOnly.FromDateTime(DateTime.UtcNow), ct);
        return NoContent();
    }
}
