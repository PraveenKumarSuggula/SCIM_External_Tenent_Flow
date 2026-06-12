using Microsoft.AspNetCore.Mvc;
using MSDCAR_SCIM_Prototype.Data;
using MSDCAR_SCIM_Prototype.Entities;
using MSDCAR_SCIM_Prototype.Services;

namespace MSDCAR_SCIM_Prototype.Controllers;

[ApiController]
[Route("api/admin/scim-tokens")]
public class AdminScimTokensController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ScimTokenService _tokenService;

    public AdminScimTokensController(AppDbContext db, ScimTokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

    [HttpPost("generate")]
    public async Task<IActionResult> GenerateToken()
    {
        var plainToken = _tokenService.GenerateToken();
        var tokenHash = _tokenService.HashToken(plainToken);

        var token = new ScimToken
        {
            TokenName = "SCIM-Praveen-Prototype",
            TokenHash = tokenHash,
            IsActive = true,
            ExpiresAt = DateTime.UtcNow.AddMonths(6),
            CreatedBy = "prototype-admin",
            CreatedDate = DateTime.UtcNow
        };

        _db.ScimTokens.Add(token);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = "Copy this token now. It will not be shown again.",
            tokenName = token.TokenName,
            token = plainToken,
            expiresAt = token.ExpiresAt
        });
    }

    [HttpGet]
    public IActionResult GetTokens()
    {
        var tokens = _db.ScimTokens
            .Select(x => new
            {
                x.Id,
                x.TokenName,
                x.IsActive,
                x.ExpiresAt,
                x.CreatedBy,
                x.CreatedDate,
                x.LastUsedDate,
                x.RevokedDate
            })
            .ToList();

        return Ok(tokens);
    }

    [HttpPost("{id:int}/revoke")]
    public async Task<IActionResult> RevokeToken(int id)
    {
        var token = await _db.ScimTokens.FindAsync(id);

        if (token == null)
        {
            return NotFound();
        }

        token.IsActive = false;
        token.RevokedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = "Token revoked successfully."
        });
    }
}