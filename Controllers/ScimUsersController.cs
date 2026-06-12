using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MSDCAR_SCIM_Prototype.Data;
using MSDCAR_SCIM_Prototype.Entities;
using MSDCAR_SCIM_Prototype.Models.Scim;
using MSDCAR_SCIM_Prototype.Services;

namespace MSDCAR_SCIM_Prototype.Controllers;

[ApiController]
[Route("MSDCARApi/api/scim/v2/Users")]
public class ScimUsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ScimAuthService _authService;
    private readonly ScimAuditService _auditService;

    public ScimUsersController(
        AppDbContext db,
        ScimAuthService authService,
        ScimAuditService auditService)
    {
        _db = db;
        _authService = authService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers([FromQuery] string? filter)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var query = _db.ExternalUsers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter) && filter.Contains("userName", StringComparison.OrdinalIgnoreCase))
        {
            var email = ExtractFilterValue(filter);

            if (!string.IsNullOrWhiteSpace(email))
            {
                query = query.Where(x => x.UserName == email || x.Email == email);
            }
        }

        var users = await query.ToListAsync();
        var resources = users.Select(MapToScimUser).ToList();

        return Ok(new ScimListResponse<ScimUser>
        {
            TotalResults = resources.Count,
            ItemsPerPage = resources.Count,
            Resources = resources
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetUserById(string id)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var user = await _db.ExternalUsers.FirstOrDefaultAsync(x => x.ExternalUserId == id);

        if (user == null)
        {
            return NotFound();
        }

        return Ok(MapToScimUser(user));
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] ScimUser request)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var email = request.Emails.FirstOrDefault(x => x.Primary)?.Value
                    ?? request.Emails.FirstOrDefault()?.Value
                    ?? request.UserName;

        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new ScimError
            {
                Detail = "Email or userName is required.",
                Status = "400"
            });
        }

        var externalUserId = request.ExternalId ?? request.Id ?? Guid.NewGuid().ToString();

        var user = await _db.ExternalUsers.FirstOrDefaultAsync(x =>
            x.ExternalUserId == externalUserId || x.Email == email);

        if (user == null)
        {
            user = new ExternalUser
            {
                ExternalUserId = externalUserId,
                UserName = request.UserName,
                Email = email,
                FirstName = request.Name?.GivenName,
                LastName = request.Name?.FamilyName,
                DisplayName = request.DisplayName,
                IsActive = request.Active,
                CreatedDate = DateTime.UtcNow,
                LastProvisionedDate = DateTime.UtcNow
            };

            _db.ExternalUsers.Add(user);
            await _db.SaveChangesAsync();

            await _auditService.LogAsync(Request, externalUserId, "CreateUser", 201, "User created.");

            return Created(
                $"/MSDCARApi/api/scim/v2/Users/{user.ExternalUserId}",
                MapToScimUser(user)
            );
        }

        user.UserName = request.UserName;
        user.Email = email;
        user.FirstName = request.Name?.GivenName;
        user.LastName = request.Name?.FamilyName;
        user.DisplayName = request.DisplayName;
        user.IsActive = request.Active;
        user.UpdatedDate = DateTime.UtcNow;
        user.LastProvisionedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(Request, externalUserId, "UpdateExistingUserFromCreate", 200, "Existing user updated.");

        return Ok(MapToScimUser(user));
    }

    [HttpPatch("{id}")]
    public async Task<IActionResult> PatchUser(string id, [FromBody] ScimPatchRequest request)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var user = await _db.ExternalUsers.FirstOrDefaultAsync(x => x.ExternalUserId == id);

        if (user == null)
        {
            return NotFound();
        }

        foreach (var operation in request.Operations)
        {
            var path = operation.Path?.ToLowerInvariant();

            if (path == "active")
            {
                user.IsActive = operation.Value.GetBoolean();
            }
            else if (path == "name.givenname")
            {
                user.FirstName = operation.Value.GetString();
            }
            else if (path == "name.familyname")
            {
                user.LastName = operation.Value.GetString();
            }
            else if (path == "displayname")
            {
                user.DisplayName = operation.Value.GetString();
            }
            else if (path == "username")
            {
                user.UserName = operation.Value.GetString() ?? user.UserName;
            }
        }

        user.UpdatedDate = DateTime.UtcNow;
        user.LastProvisionedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(Request, id, "PatchUser", 200, "User patched.");

        return Ok(MapToScimUser(user));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(string id)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var user = await _db.ExternalUsers.FirstOrDefaultAsync(x => x.ExternalUserId == id);

        if (user == null)
        {
            return NotFound();
        }

        user.IsActive = false;
        user.UpdatedDate = DateTime.UtcNow;
        user.LastProvisionedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(Request, id, "DisableUser", 200, "User disabled.");

        return NoContent();
    }

    private static ScimUser MapToScimUser(ExternalUser user)
    {
        return new ScimUser
        {
            Id = user.ExternalUserId,
            ExternalId = user.ExternalUserId,
            UserName = user.UserName,
            DisplayName = user.DisplayName,
            Active = user.IsActive,
            Name = new ScimName
            {
                GivenName = user.FirstName,
                FamilyName = user.LastName
            },
            Emails = new List<ScimEmail>
            {
                new()
                {
                    Value = user.Email,
                    Type = "work",
                    Primary = true
                }
            }
        };
    }

    private static string ExtractFilterValue(string filter)
    {
        var firstDouble = filter.IndexOf('"');
        var lastDouble = filter.LastIndexOf('"');

        if (firstDouble >= 0 && lastDouble > firstDouble)
        {
            return filter.Substring(firstDouble + 1, lastDouble - firstDouble - 1);
        }

        var firstSingle = filter.IndexOf('\'');
        var lastSingle = filter.LastIndexOf('\'');

        if (firstSingle >= 0 && lastSingle > firstSingle)
        {
            return filter.Substring(firstSingle + 1, lastSingle - firstSingle - 1);
        }

        return string.Empty;
    }
}