using Microsoft.AspNetCore.Mvc;
using Sanayi.Application.Abstractions;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public class HealthController : ControllerBase
{
    private readonly SanayiDbContext _db;
    private readonly IClock _clock;

    public HealthController(SanayiDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    /// <summary>Public. The app and the README use it to check that the API and the database are reachable.</summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var dbOk = await _db.Database.CanConnectAsync(ct);

        var body = new
        {
            status = dbOk ? "ok" : "degraded",
            database = dbOk ? "up" : "down",
            utcNow = _clock.UtcNow
        };

        return dbOk ? Ok(body) : StatusCode(StatusCodes.Status503ServiceUnavailable, body);
    }
}
