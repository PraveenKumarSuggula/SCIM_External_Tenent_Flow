using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace MSDCAR_SCIM_Prototype.Controllers;

[ApiController]
[Route("api/debug")]
public class DebugController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public DebugController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet("db-test")]
    public async Task<IActionResult> TestDatabase()
    {
        try
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "DefaultConnection is missing."
                });
            }

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.ScimTokens", connection);
            var count = await command.ExecuteScalarAsync();

            return Ok(new
            {
                success = true,
                message = "Database connection successful.",
                scimTokenCount = count
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                error = ex.Message,
                innerError = ex.InnerException?.Message
            });
        }
    }
}