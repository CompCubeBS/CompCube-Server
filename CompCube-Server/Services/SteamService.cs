using System.Collections.Concurrent;
using System.Reflection.Metadata;
using CompCube_Server.Config;
using CompCube_Server.Interfaces;
using CompCube_Server.Services.Auth;
using CompCube.Models.CompCube_Models.Models.Auth;
using Newtonsoft.Json.Linq;
using Steamworks;

namespace CompCube_Server.Services;

public class SteamService : IDisposable
{
    private readonly ConfigHelper _config;
    private readonly ILogger<SteamService> _logger;

    private const uint BEATSABER_STEAM_APP_ID = 620980;
    
    private readonly ConcurrentDictionary<ulong, TaskCompletionSource<bool>> _pendingAuthResponses = new();
    private readonly ConcurrentDictionary<ulong, uint> _activeTickets = new();
    
    private Callback<ValidateAuthTicketResponse_t> _validateTicketCallback;

    private readonly HttpClient _httpClient = new();

    public async Task<SteamUser?> GetProfile(ulong steamId)
    {
        var response = await _httpClient.GetAsync($"https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v0002/?key={_config.SteamWebApiKey}&steamids={steamId}");

        if (!response.IsSuccessStatusCode)
            return null;
        
        return SteamUser.FromJson(await response.Content.ReadAsStringAsync());
    }
    
    public void CancelAuthTicket(ulong steamUserId)
    {
        _pendingAuthResponses.TryRemove(steamUserId, out _);
        _activeTickets.TryRemove(steamUserId, out var ticket);
        
        SteamGameServer.EndAuthSession(new CSteamID(steamUserId));
        
        _logger.LogInformation("cancelled auth ticket");
    }

    public SteamService(ConfigHelper config, ILogger<SteamService> logger)
    {
        _config = config;
        _logger = logger;

        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "steam_appid.txt"), BEATSABER_STEAM_APP_ID.ToString());

        var initialized =
            GameServer.Init(0, 27016, 27017, EServerMode.eServerModeAuthenticationAndSecure, "1.0.0.0");

        if (!initialized)
        {
            logger.LogError("Failed to init Steam server");
            return;
        }
        
        _validateTicketCallback = Callback<ValidateAuthTicketResponse_t>.CreateGameServer(HandleAuthTicketResponse);
        
        SteamGameServer.LogOnAnonymous();

        Task.Factory.StartNew(() =>
        {
            while (true)
            {
                GameServer.RunCallbacks();
                Thread.Sleep(16);
            }
        }, TaskCreationOptions.LongRunning);
    }

    private void HandleAuthTicketResponse(ValidateAuthTicketResponse_t validateAuthTicketResponseT)
    {
        _logger.LogInformation($"ticket response recieved {validateAuthTicketResponseT.m_eAuthSessionResponse.ToString()}");
        
        if (!_pendingAuthResponses.TryRemove(validateAuthTicketResponseT.m_SteamID.m_SteamID, out var tcs))
        {
            CancelAuthTicket(validateAuthTicketResponseT.m_SteamID.m_SteamID);
            tcs?.SetResult(false);
            return;
        }

        tcs.SetResult(validateAuthTicketResponseT.m_eAuthSessionResponse == EAuthSessionResponse.k_EAuthSessionResponseOK);
    }

    public async Task<bool> IsUserAuthenticated(ulong steamId, byte[] ticket, CancellationToken ct)
    {
        if (!SteamGameServer.BLoggedOn())
            _logger.LogInformation("not logged on yet");
        
        _logger.LogInformation($"starting auth session for {steamId}");

        if (!_pendingAuthResponses.TryAdd(steamId, new TaskCompletionSource<bool>()))
            throw new Exception("User already present!");
        
        var ticketResult = SteamGameServer.BeginAuthSession(ticket, ticket.Length, new CSteamID(steamId));

        var result = await _pendingAuthResponses[steamId].Task.WaitAsync(ct);
        
        return result;
    }

    public void Dispose() => SteamGameServer.LogOff();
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