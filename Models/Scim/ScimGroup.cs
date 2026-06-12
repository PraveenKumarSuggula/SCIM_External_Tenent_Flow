using System.Text.Json.Serialization;

namespace MSDCAR_SCIM_Prototype.Models.Scim;

public class ScimGroup
{
    public List<string> Schemas { get; set; } = new()
    {
        "urn:ietf:params:scim:schemas:core:2.0:Group"
    };

    public string? Id { get; set; }
    public string? ExternalId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public List<ScimGroupMember> Members { get; set; } = new();
}

public class ScimGroupMember
{
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    [JsonPropertyName("display")]
    public string? Display { get; set; }
}