using System.Security.Cryptography;
using System.Text;

namespace MSDCAR_SCIM_Prototype.Services;

public class ScimTokenService
{
    public string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(48);

        var token = Convert.ToBase64String(bytes)
            .Replace("+", "")
            .Replace("/", "")
            .Replace("=", "");

        return $"msdcar_scim_{token}";
    }

    public string HashToken(string token)
    {
        using var sha256 = SHA256.Create();

        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = sha256.ComputeHash(bytes);

        return Convert.ToBase64String(hash);
    }
}