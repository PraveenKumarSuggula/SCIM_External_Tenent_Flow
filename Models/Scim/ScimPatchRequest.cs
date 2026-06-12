using System.Text.Json;

namespace MSDCAR_SCIM_Prototype.Models.Scim;

public class ScimPatchRequest
{
    public List<string> Schemas { get; set; } = new();
    public List<ScimPatchOperation> Operations { get; set; } = new();
}

public class ScimPatchOperation
{
    public string Op { get; set; } = string.Empty;
    public string? Path { get; set; }
    public JsonElement Value { get; set; }
}