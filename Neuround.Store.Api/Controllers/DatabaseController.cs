using Neuround.Store.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Controllers;

[ApiController]
[Route("api/v1/database")]
public class DatabaseController : ControllerBase
{
    private readonly NeuroundStoreDbContext _dbContext;

    public DatabaseController(NeuroundStoreDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("health")]
    public async Task<IActionResult> CheckConnection()
    {
        var canConnect = await _dbContext.Database.CanConnectAsync();

        if (!canConnect)
        {
            return StatusCode(503, new
            {
                status = "Unavailable",
                database = "Neuround.Store"
            });
        }

        return Ok(new
        {
            status = "Connected",
            database = "Neuround.Store",
            timestamp = DateTimeOffset.UtcNow
        });
    }
}