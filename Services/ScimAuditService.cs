using MSDCAR_SCIM_Prototype.Data;
using MSDCAR_SCIM_Prototype.Entities;

namespace MSDCAR_SCIM_Prototype.Services;

public class ScimAuditService
{
    private readonly AppDbContext _db;

    public ScimAuditService(AppDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(
        HttpRequest request,
        string? externalId,
        string operationType,
        int statusCode,
        string? message)
    {
        var log = new ScimAuditLog
        {
            Endpoint = request.Path,
            HttpMethod = request.Method,
            ExternalId = externalId,
            OperationType = operationType,
            StatusCode = statusCode,
            Message = message,
            CreatedDate = DateTime.UtcNow
        };

        _db.ScimAuditLogs.Add(log);
        await _db.SaveChangesAsync();
    }
}