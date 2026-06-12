namespace MSDCAR_SCIM_Prototype.Models.Scim;

public class ScimUser
{
    public List<string> Schemas { get; set; } = new()
    {
        "urn:ietf:params:scim:schemas:core:2.0:User"
    };

    public string? Id { get; set; }
    public string? ExternalId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public ScimName? Name { get; set; }
    public string? DisplayName { get; set; }

    public bool Active { get; set; } = true;

    public List<ScimEmail> Emails { get; set; } = new();
}

public class ScimName
{
    public string? GivenName { get; set; }
    public string? FamilyName { get; set; }
}

public class ScimEmail
{
    public string? Value { get; set; }
    public string? Type { get; set; }
    public bool Primary { get; set; }
}