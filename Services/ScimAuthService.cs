using Microsoft.EntityFrameworkCore;
using MSDCAR_SCIM_Prototype.Data;

namespace MSDCAR_SCIM_Prototype.Services;

public class ScimAuthService
{
    private readonly AppDbContext _db;
    private readonly ScimTokenService _tokenService;

    public ScimAuthService(AppDbContext db, ScimTokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

    public async Task<bool> IsValidAsync(HttpRequest request)
    {
        var authHeader = request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(authHeader) ||
            !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var incomingToken = authHeader["Bearer ".Length..].Trim();

        if (string.IsNullOrWhiteSpace(incomingToken))
        {
            return false;
        }

        var incomingHash = _tokenService.HashToken(incomingToken);

        var tokenRecord = await _db.ScimTokens.FirstOrDefaultAsync(x =>
            x.TokenHash == incomingHash &&
            x.IsActive &&
            x.RevokedDate == null &&
            (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow));

        if (tokenRecord == null)
        {
            return false;
        }

        tokenRecord.LastUsedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return true;
    }
}