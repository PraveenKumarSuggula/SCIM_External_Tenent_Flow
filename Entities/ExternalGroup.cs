namespace MSDCAR_SCIM_Prototype.Entities;

public class ExternalGroup
{
    public int Id { get; set; }

    public string ExternalGroupId { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;

    public int? VendorId { get; set; }
    public string MappingStatus { get; set; } = "PendingVendorMapping";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
}