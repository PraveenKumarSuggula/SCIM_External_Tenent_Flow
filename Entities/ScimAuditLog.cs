namespace MSDCAR_SCIM_Prototype.Entities;

public class ScimAuditLog
{
    public long Id { get; set; }

    public string Endpoint { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = string.Empty;
    public string? ExternalId { get; set; }
    public string? OperationType { get; set; }

    public int StatusCode { get; set; }
    public string? Message { get; set; }

    public DateTime CreatedDate { get; set; }
}