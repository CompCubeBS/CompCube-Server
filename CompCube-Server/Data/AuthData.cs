using System.Security.Cryptography;
using System.Text;
using CompCube_Server.Data.Schema;

namespace CompCube_Server.Data;

public class AuthData(IServiceScopeFactory scopeService, ILogger<AuthData> logger)
{
    public void ServiceScope

    private static string Hash(string value)
    {
        byte[] inputBytes = Encoding.UTF8.GetBytes(value);
        byte[] hashBytes = SHA256.HashData(inputBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}