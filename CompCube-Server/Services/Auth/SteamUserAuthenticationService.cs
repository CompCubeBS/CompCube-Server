using System.Collections.Concurrent;
using CompCube_Server.Data;
using CompCube_Server.Interfaces;
using Steamworks;

namespace CompCube_Server.Services.Auth;

public class SteamUserAuthenticationService(UserData userData, SteamService steamService, ILogger<SteamUserAuthenticationService> logger) : IUserAuthenticationService
{
    public async Task<bool> AuthenticateUser(AuthenticationContext context)
    {
        var authResult = await steamService.IsUserAuthenticated(context.UserId, context.Ticket, context.CancellationToken);
        
        logger.LogInformation("Steam authentication failed with result {authResult}", authResult);

        if (authResult != AuthResponse.OK)
            return false;

        
        
        userData.Upsert(context.UserId, );
        
        return true;
    }
}