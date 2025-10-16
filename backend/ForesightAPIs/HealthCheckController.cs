using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ForesightDAL.DBContexts;

[ApiController]
[Route("api/[controller]")]
public class HealthCheckController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<HealthCheckController> _logger;

    public class HealthCheckResponse
    {
        public bool IsHealthy { get; set; }
        public string Status { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime CheckedAt { get; set; }
    }

    public HealthCheckController(AppDbContext dbContext, ILogger<HealthCheckController> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpGet("database")]
    public async Task<ActionResult<HealthCheckResponse>> CheckDatabaseHealth()
    {
        var response = new HealthCheckResponse
        {
            CheckedAt = DateTime.UtcNow
        };

        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync();
            if (canConnect)
            {
                response.IsHealthy = true;
                response.Status = "Connected";
                response.ErrorMessage = null;
                _logger.LogInformation("Database health check passed at {CheckedAt}", response.CheckedAt);
                return Ok(response);
            }
            else
            {
                response.IsHealthy = false;
                response.Status = "Cannot Connect";
                response.ErrorMessage = "Database connection test failed";
                _logger.LogError("Database health check failed at {CheckedAt}", response.CheckedAt);
                return new ObjectResult(response) { StatusCode = StatusCodes.Status503ServiceUnavailable };
            }
        }
        catch (Exception ex)
        {
            response.IsHealthy = false;
            response.Status = "Error";
            response.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Database health check threw exception at {CheckedAt}", response.CheckedAt);
            return new ObjectResult(response) { StatusCode = StatusCodes.Status503ServiceUnavailable };
        }
    }
}