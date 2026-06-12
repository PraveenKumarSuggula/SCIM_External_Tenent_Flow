namespace MSDCAR_SCIM_Prototype.Models.Scim;

public class ScimError
{
    public List<string> Schemas { get; set; } = new()
    {
        "urn:ietf:params:scim:api:messages:2.0:Error"
    };

    public string Detail { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
}