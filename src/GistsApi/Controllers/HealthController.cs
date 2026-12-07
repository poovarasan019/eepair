using Microsoft.AspNetCore.Mvc;

namespace GistsApi.Controllers;

/// <summary>
/// Lightweight liveness/readiness endpoint for container orchestration and smoke checks.
/// </summary>
[ApiController]
public sealed class HealthController : ControllerBase
{
    [HttpGet("/health")]
    public IActionResult GetHealth() => Ok(new { status = "ok" });
}
