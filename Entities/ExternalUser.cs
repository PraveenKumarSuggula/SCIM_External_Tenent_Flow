namespace MSDCAR_SCIM_Prototype.Entities;

public class ExternalUser
{
    public int Id { get; set; }

    public string ExternalUserId { get; set; } = string.Empty;
    public string? ExternalGroupId { get; set; }

    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? DisplayName { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public DateTime? LastProvisionedDate { get; set; }
}