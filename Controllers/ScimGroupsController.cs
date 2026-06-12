using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MSDCAR_SCIM_Prototype.Data;
using MSDCAR_SCIM_Prototype.Entities;
using MSDCAR_SCIM_Prototype.Models.Scim;
using MSDCAR_SCIM_Prototype.Services;
using System.Text.Json;

namespace MSDCAR_SCIM_Prototype.Controllers;

[ApiController]
[Route("MSDCARApi/api/scim/v2/Groups")]
public class ScimGroupsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ScimAuthService _authService;
    private readonly ScimAuditService _auditService;

    public ScimGroupsController(
        AppDbContext db,
        ScimAuthService authService,
        ScimAuditService auditService)
    {
        _db = db;
        _authService = authService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> GetGroups([FromQuery] string? filter)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var query = _db.ExternalGroups.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter) && filter.Contains("displayName", StringComparison.OrdinalIgnoreCase))
        {
            var groupName = ExtractFilterValue(filter);

            if (!string.IsNullOrWhiteSpace(groupName))
            {
                query = query.Where(x => x.GroupName == groupName);
            }
        }

        var groups = await query.ToListAsync();
        var resources = groups.Select(MapToScimGroup).ToList();

        return Ok(new ScimListResponse<ScimGroup>
        {
            TotalResults = resources.Count,
            ItemsPerPage = resources.Count,
            Resources = resources
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetGroupById(string id)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var group = await _db.ExternalGroups.FirstOrDefaultAsync(x => x.ExternalGroupId == id);

        if (group == null)
        {
            return NotFound();
        }

        return Ok(MapToScimGroup(group));
    }

    [HttpPost]
    public async Task<IActionResult> CreateGroup([FromBody] ScimGroup request)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return BadRequest(new ScimError
            {
                Detail = "displayName is required.",
                Status = "400"
            });
        }

        var externalGroupId = request.ExternalId ?? request.Id ?? Guid.NewGuid().ToString();

        var group = await _db.ExternalGroups.FirstOrDefaultAsync(x => x.ExternalGroupId == externalGroupId);

        if (group == null)
        {
            group = new ExternalGroup
            {
                ExternalGroupId = externalGroupId,
                GroupName = request.DisplayName,
                VendorId = null,
                MappingStatus = "PendingVendorMapping",
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            };

            _db.ExternalGroups.Add(group);
            await _db.SaveChangesAsync();

            await UpdateGroupMembers(externalGroupId, request.Members);

            await _auditService.LogAsync(Request, externalGroupId, "CreateGroup", 201, "Group created.");

            return Created(
                $"/MSDCARApi/api/scim/v2/Groups/{group.ExternalGroupId}",
                MapToScimGroup(group)
            );
        }

        group.GroupName = request.DisplayName;
        group.IsActive = true;
        group.UpdatedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await UpdateGroupMembers(externalGroupId, request.Members);

        await _auditService.LogAsync(Request, externalGroupId, "UpdateExistingGroupFromCreate", 200, "Existing group updated.");

        return Ok(MapToScimGroup(group));
    }

    [HttpPatch("{id}")]
    public async Task<IActionResult> PatchGroup(string id, [FromBody] ScimPatchRequest request)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var group = await _db.ExternalGroups.FirstOrDefaultAsync(x => x.ExternalGroupId == id);

        if (group == null)
        {
            return NotFound();
        }

        foreach (var operation in request.Operations)
        {
            var path = operation.Path?.ToLowerInvariant();

            if (path == "displayname")
            {
                group.GroupName = operation.Value.GetString() ?? group.GroupName;
            }
            else if (path == "members" || string.IsNullOrWhiteSpace(path))
            {
                var members = ReadMembers(operation.Value);

                if (!members.Any()) // 
                {
                    return BadRequest(new
                    {
                        message = "No members were parsed from PATCH request."
                    });
                }

                if (members.Any())
                {
                    await UpdateGroupMembers(id, members);
                }
            }
        }

        group.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _auditService.LogAsync(Request, id, "PatchGroup", 200, "Group patched.");

        return Ok(MapToScimGroup(group));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteGroup(string id)
    {
        if (!await _authService.IsValidAsync(Request))
        {
            return Unauthorized();
        }

        var group = await _db.ExternalGroups.FirstOrDefaultAsync(x => x.ExternalGroupId == id);

        if (group == null)
        {
            return NotFound();
        }

        group.IsActive = false;
        group.UpdatedDate = DateTime.UtcNow;

        var users = await _db.ExternalUsers
            .Where(x => x.ExternalGroupId == id)
            .ToListAsync();

        foreach (var user in users)
        {
            user.ExternalGroupId = null;
            user.UpdatedDate = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(Request, id, "DisableGroup", 200, "Group disabled.");

        return NoContent();
    }

    private async Task UpdateGroupMembers(string externalGroupId, List<ScimGroupMember> members)
    {
        foreach (var member in members)
        {
            if (string.IsNullOrWhiteSpace(member.Value))
            {
                continue;
            }

            var user = await _db.ExternalUsers.FirstOrDefaultAsync(x =>
                x.ExternalUserId == member.Value ||
                x.Email == member.Display ||
                x.UserName == member.Display);

            if (user != null)
            {
                user.ExternalGroupId = externalGroupId;
                user.UpdatedDate = DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync();
    }

    private static List<ScimGroupMember> ReadMembers(JsonElement value)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        try
        {
            if (value.ValueKind == JsonValueKind.Array)
            {
                return value.Deserialize<List<ScimGroupMember>>(options)
                       ?? new List<ScimGroupMember>();
            }

            if (value.ValueKind == JsonValueKind.Object &&
                value.TryGetProperty("members", out var membersElement) &&
                membersElement.ValueKind == JsonValueKind.Array)
            {
                return membersElement.Deserialize<List<ScimGroupMember>>(options)
                       ?? new List<ScimGroupMember>();
            }
        }
        catch
        {
            return new List<ScimGroupMember>();
        }

        return new List<ScimGroupMember>();
    }

    private ScimGroup MapToScimGroup(ExternalGroup group)
    {
        //return new ScimGroup
        //{
        //    Id = group.ExternalGroupId,
        //    ExternalId = group.ExternalGroupId,
        //    DisplayName = group.GroupName
        //};

        var members = _db.ExternalUsers
        .Where(x => x.ExternalGroupId == group.ExternalGroupId && x.IsActive)
        .Select(x => new ScimGroupMember
        {
            Value = x.ExternalUserId,
            Display = x.Email
        })
        .ToList();

        return new ScimGroup
        {
            Id = group.ExternalGroupId,
            ExternalId = group.ExternalGroupId,
            DisplayName = group.GroupName,
            Members = members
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