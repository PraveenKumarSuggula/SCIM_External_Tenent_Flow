using Microsoft.AspNetCore.Mvc;
using MSDCAR_SCIM_Prototype.Services;

namespace MSDCAR_SCIM_Prototype.Controllers;

[ApiController]
[Route("MSDCARApi/api/scim/v2")]
public class ScimConfigController : ControllerBase
{
    private readonly ScimAuthService _authService;

    public ScimConfigController(ScimAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet("ServiceProviderConfig")]
    public async Task<IActionResult> GetServiceProviderConfig()
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        return Ok(new
        {
            schemas = new[]
            {
                "urn:ietf:params:scim:schemas:core:2.0:ServiceProviderConfig"
            },
            patch = new { supported = true },
            bulk = new { supported = false },
            filter = new { supported = true, maxResults = 100 },
            changePassword = new { supported = false },
            sort = new { supported = false },
            etag = new { supported = false },
            authenticationSchemes = new[]
            {
                new
                {
                    type = "oauthbearertoken",
                    name = "OAuth Bearer Token",
                    description = "Bearer token authentication"
                }
            }
        });
    }
}