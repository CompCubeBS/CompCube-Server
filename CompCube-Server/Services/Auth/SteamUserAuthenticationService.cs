using System.Collections.Concurrent;
using CompCube_Server.Config;
using CompCube_Server.Data;
using CompCube_Server.Interfaces;
using Newtonsoft.Json.Linq;
using Steamworks;

namespace CompCube_Server.Services.Auth;

public class SteamUserAuthenticationService(UserData userData, SteamService steamService, ILogger<SteamUserAuthenticationService> logger, ConfigHelper configHelper) : IUserAuthenticationService
{
    public async Task<bool> AuthenticateUser(AuthenticationContext context)
    {
        var authResult = await steamService.IsUserAuthenticated(context.UserId, context.Ticket, context.CancellationToken);
        
        if (!authResult)
            logger.LogInformation("Steam authentication failed with result {authResult}", authResult);

        if (!authResult)
            return false;

        var steamUser = await steamService.GetProfile(context.UserId);

        if (steamUser == null)
            return false;
        
        userData.Upsert(context.UserId, steamUser.username, steamUser.avatarUrl, steamUser.country);
        
        return true;
    }
    
    public void InvalidateUserAuthentication(ulong userId) => steamService.CancelAuthTicket(userId);
}