using System.Security.Cryptography;
using System.Text;
using CompCube_Server.Data.Schema;
using CompCube_Server.Interfaces;

namespace CompCube_Server.Data;

public class AuthData(IServiceScopeFactory scopeService, UserData userData, ILogger<AuthData> logger)
{
    public void AddAuthToken(string token, ulong platformId, AuthenticationContext.AuthenticationProvider platform,
        string returnTo)
    {
        try
        {
            using var scope = scopeService.CreateScope();

            var context = scope.ServiceProvider.GetService<DataContext>()!;

            var oauthState = new AuthenticationToken
            {
                StateHash = Hash(token),
                ReturnTo = returnTo,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                CreatedAt = DateTime.UtcNow,
                ConsumedAt = DateTime.UtcNow,
                PlatformId = platformId,
                Platform = platform
            };

            context.AuthTokens.Add(oauthState);

            context.SaveChanges();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, $"Failed to add oauth state {token}");
            throw;
        }
    }

    public void AddRefreshToken(string token, ulong platformId)
    {
        using var scope = scopeService.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;

        context.RefreshTokens.Add(new RefreshToken
        {
            TokenHash = Hash(token),
            PlatformId = platformId,
            DateIssued = DateTimeOffset.UtcNow,
            DateExpires = DateTimeOffset.UtcNow.AddDays(365),
            DateRevoked = null,
        });

        context.SaveChanges();
    }

    public bool ConsumeRefreshToken(string token, out ulong platformId)
    {
        using var scope = scopeService.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var refreshToken = context.RefreshTokens.Find(Hash(token));
        
        if (refreshToken == null)
        {
            platformId = 0;
            return false;
        }
        
        refreshToken.DateRevoked = DateTimeOffset.UtcNow;

        context.SaveChanges();
        platformId = refreshToken.PlatformId;
        return true;
    }

    public AuthenticationToken? ConsumeOAuthState(string state)
    {
        using var scope = scopeService.CreateScope();
        var context = scope.ServiceProvider.GetService<DataContext>()!;

        var hashedState = Hash(state);
        
        var authState = context.AuthTokens
            .Where(i => i.ConsumedAt == null)
            .Where(i => i.ExpiresAt > DateTime.UtcNow)
            .FirstOrDefault(i => i.StateHash == hashedState);

        if (authState == null)
            return null;

        try
        {
            authState.ConsumedAt = DateTime.UtcNow;
            context.SaveChanges();
            
            return authState;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, $"Failed to consume oauth state {state}");
            throw;
        }
    }

    private static string Hash(string value)
    {
        byte[] inputBytes = Encoding.UTF8.GetBytes(value);
        byte[] hashBytes = SHA256.HashData(inputBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}