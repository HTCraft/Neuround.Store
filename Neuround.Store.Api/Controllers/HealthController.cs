
using Microsoft.AspNetCore.Mvc;

namespace Neuround.Store.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "Healthy",
            service = "Neuround.Store.Api",
            timestamp = DateTimeOffset.UtcNow
        });
    }
}
