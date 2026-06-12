namespace MSDCAR_SCIM_Prototype.Entities;

public class ScimToken
{
    public int Id { get; set; }

    public string TokenName { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime? ExpiresAt { get; set; }

    public string? CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; }

    public DateTime? LastUsedDate { get; set; }
    public DateTime? RevokedDate { get; set; }
}