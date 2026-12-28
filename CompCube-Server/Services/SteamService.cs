using System.Collections.Concurrent;
using CompCube_Server.Interfaces;
using CompCube_Server.Services.Auth;
using Steamworks;

namespace CompCube_Server.Services;

public class SteamService : IDisposable
{
    private const uint BEATSABER_STEAM_APP_ID = 620980;
    
    private readonly ConcurrentDictionary<ulong, TaskCompletionSource<AuthResponse>> _pendingAuthResponses = new();

    public SteamService()
    {
        var serverInit = new SteamServerInit()
        {
            ModDir = "CompCube",
            GameDescription = "CompCube",
            Secure = true,
            GamePort = 27015,
            QueryPort = 0,
            VersionString = "1.0.0.0",
        };

        var app = new AppId()
        {
            Value = BEATSABER_STEAM_APP_ID
        };
        
        SteamServer.Init(app, serverInit);
        
        SteamServer.LogOnAnonymous();
        
        SteamServer.OnValidateAuthTicketResponse += HandleAuthTicketResponse;

        Task.Factory.StartNew(() =>
        {
            SteamServer.RunCallbacks();
            Thread.Sleep(16);
        }, TaskCreationOptions.LongRunning);
    }

    private void HandleAuthTicketResponse(SteamId steamId, SteamId ownerId, AuthResponse response)
    {
        if (!_pendingAuthResponses.TryRemove(steamId, out var tcs))
            return;

        tcs.SetResult(response);
    }

    public async Task<AuthResponse> IsUserAuthenticated(ulong steamId, byte[] ticket, CancellationToken ct)
    {
        SteamServer.BeginAuthSession(ticket, steamId);

        if (!_pendingAuthResponses.TryAdd(steamId, new TaskCompletionSource<AuthResponse>()))
            throw new Exception("User already present!");

        var result = await _pendingAuthResponses[steamId].Task.WaitAsync(ct);
        
        return result;
    }

    public void Dispose() => SteamServer.Shutdown();
    
}