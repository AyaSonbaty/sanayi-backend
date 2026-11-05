using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Sanayi.Infrastructure.Services;

namespace Sanayi.Api.Controllers;

/// <summary>
/// Development helpers. Outside Development every action answers 404, as if the route did not exist,
/// so nothing here can be reached on a real server.
/// </summary>
[ApiController]
[Route("api/v1/dev")]
[AllowAnonymous]
public class DevController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;

    public DevController(IWebHostEnvironment environment) => _environment = environment;

    /// <summary>
    /// Adds approved demo workers and demo bookings in every status, with their timelines, reviews and
    /// notifications. Safe to call again. reset=true first removes the demo customers' bookings.
    /// </summary>
    [HttpPost("seed-demo")]
    public async Task<IActionResult> SeedDemo(
        [FromServices] DemoDataSeeder seeder,
        [FromQuery] bool reset = false,
        CancellationToken ct = default)
    {
        if (!_environment.IsDevelopment()) return NotFound();

        var result = await seeder.SeedAsync(reset, ct);
        return Ok(result);
    }
}
