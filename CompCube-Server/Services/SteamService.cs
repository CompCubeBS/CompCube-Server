using System.Collections.Concurrent;
using CompCube_Server.Config;
using CompCube_Server.Interfaces;
using CompCube_Server.Services.Auth;
using Newtonsoft.Json.Linq;
using Steamworks;

namespace CompCube_Server.Services;

public class SteamService : IDisposable
{
    private readonly ConfigHelper _config;
    
    private const uint BEATSABER_STEAM_APP_ID = 620980;
    
    private readonly ConcurrentDictionary<ulong, TaskCompletionSource<AuthResponse>> _pendingAuthResponses = new();

    private readonly HttpClient _httpClient = new();

    public async Task<SteamUser?> GetProfile(ulong steamId)
    {
        var response = await _httpClient.GetAsync($"https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v0002/?key={_config.SteamWebApiKey}&steamids={steamId}");

        if (!response.IsSuccessStatusCode)
            return null;
        
        return SteamUser.FromJson(await response.Content.ReadAsStringAsync());
    }
    
    public SteamService(ConfigHelper config)
    {
        _config = config;
        
        var serverInit = new SteamServerInit()
        {
            ModDir = "CompCube",
            GameDescription = "CompCube",
            Secure = true,
            GamePort = 27015,
            QueryPort = 27016,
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

public record SteamUser(ulong steamId, string username, string avatarUrl, string country)
{
    public static SteamUser? FromJson(string json)
    {
        var jObj = JObject.Parse(json);

        var players = jObj["response"]!["players"]! as JArray;

        if (players!.Count == 0)
            return null;

        var player = players[0];

        var country = player["loccountrycode"]?.Value<string>() ?? "";

        return new(player["steamid"]!.Value<ulong>()!, player["personaname"]!.Value<string>()!,
            player["avatarfull"]!.Value<string>()!, country);
    }
}