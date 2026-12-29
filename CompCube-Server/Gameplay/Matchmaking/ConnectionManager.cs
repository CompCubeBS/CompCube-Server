using System.Net.WebSockets;
using CompCube_Models.Models.Packets.ServerPackets;
using CompCube_Server.Config;
using CompCube_Server.Data;
using CompCube_Server.Interfaces;
using CompCube_Server.Services;
using CompCube_Server.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompCube_Server.Gameplay.Matchmaking;

[ApiExplorerSettings(IgnoreApi = true)]
public partial class ConnectionManager(
    UserData userData,
    ILogger<ConnectionManager> logger,
    QueueManager queueManager,
    ClientFactory clientFactory,
    TimeoutManager timeoutManager,
    ConfigHelper config,
    SteamUserAuthenticationService steamUserAuthenticationService,
    OculusUserAuthenticationService oculusUserAuthenticationService)
    : ControllerBase
{
    private readonly List<IConnectedClient> _connectedClients = [];

    [Route("queue/{queueName}")]
    public async Task HandleWebSocket(string queueName)
    {
        if (!HttpContext.WebSockets.IsWebSocketRequest)
        {
            HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        
        
        
        var websocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
        
        var userId = HttpContext.Request.Headers["UserId"].FirstOrDefault();
        var ticketStr = HttpContext.Request.Headers["Ticket"].FirstOrDefault();
        var platform = HttpContext.Request.Headers["Platform"].FirstOrDefault();
        var region = HttpContext.Request.Headers["CF-IPCountry"].FirstOrDefault();
        var userName = HttpContext.Request.Headers["UserName"].FirstOrDefault();

        if (ticketStr == null || userId == null || platform == null || !int.TryParse(platform, out var platformAsInt) || (platformAsInt != 0 && platformAsInt != 1) || userName == null)
        {
            await websocket.SendAsync(new ArraySegment<byte>(new AbruptDisconnectionPacket("Bad request!").SerializeToBytes()), WebSocketMessageType.Text, true, CancellationToken.None);
            await websocket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
            return;
        }
        
        var ticket = Convert.FromBase64String(ticketStr);

        var platformEnum = (AuthenticationContext.AuthenticationProvider) platformAsInt;

        IUserAuthenticationService authenticator = steamUserAuthenticationService;

        if (platformEnum == AuthenticationContext.AuthenticationProvider.Oculus)
            authenticator = oculusUserAuthenticationService;

        if (!await authenticator.AuthenticateUser(new AuthenticationContext(ticket, ulong.Parse(userId), platformEnum,
                region ?? "", userName, HttpContext.RequestAborted)))
        {
            await websocket.SendAsync(new ArraySegment<byte>(new AbruptDisconnectionPacket("Failed to authenticate!").SerializeToBytes()), WebSocketMessageType.Text, true, CancellationToken.None);
            await websocket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
            steamUserAuthenticationService.InvalidateUserAuthentication(ulong.Parse(userId));
            return;
        }
        
        if (_connectedClients.Any(i => i.UserProfile.PlatformId == userId))
        {
            await websocket.SendAsync(new ArraySegment<byte>(new AbruptDisconnectionPacket("You are logged in from another location!").SerializeToBytes()), WebSocketMessageType.Text, true, CancellationToken.None);
            await websocket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
            steamUserAuthenticationService.InvalidateUserAuthentication(ulong.Parse(userId));
            return;
        }
        
        var tcs = new TaskCompletionSource();

        var userInfo = userData.GetUserProfileByPlatformId(userId);

        if (userInfo == null)
        {
            await websocket.SendAsync(new ArraySegment<byte>(new AbruptDisconnectionPacket("UserData does not exist!").SerializeToBytes()), WebSocketMessageType.Text, true, CancellationToken.None);
            await websocket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
            steamUserAuthenticationService.InvalidateUserAuthentication(ulong.Parse(userId));
            return;
        }

        var connectedClient = clientFactory.Create(userInfo, websocket, platformEnum, tcs, HttpContext.RequestAborted);
        connectedClient.OnDisconnected += OnDisconnected;
        
        if (userInfo.Banned)
        {
            await connectedClient.DisconnectAbruptlyAsync("You have been banned from CompCube.");
            return;
        }

        if (timeoutManager.IsUserTimedOut(userId))
        {
            await connectedClient.DisconnectAbruptlyAsync($"You have been timed out temporarily.\nTry again in {(int) timeoutManager.GetRemainingTimeoutTime(userId).TotalMinutes + 1} minute(s)");
            return;
        }

        if (config.WhitelistEnabled && !config.WhitelistedIds.Contains(userId))
        {
            await connectedClient.DisconnectAbruptlyAsync("You are not whitelisted!");
            return;
        }
        
        var queue = queueManager.GetQueueFromName(queueName);

        if (queue == null)
        {
            await connectedClient.DisconnectAbruptlyAsync("Invalid Queue!");
            return;
        }
        
        _connectedClients.Add(connectedClient);
        
        queue.AddClientToPool(connectedClient);
        
        LogUsernameUseridJoinedQueueQueue(logger, userInfo.UserName, userId, queue);
        
        await tcs.Task;
    }

    private void OnDisconnected(IConnectedClient client)
    {
        client.OnDisconnected -= OnDisconnected;
        
        _connectedClients.Remove(client);
        LogUserinfousernameUserinfouseridDisconnected(logger, client.UserProfile.UserName, client.UserProfile.PlatformId);
        
        if (client.Platform == AuthenticationContext.AuthenticationProvider.Steam)
            steamUserAuthenticationService.InvalidateUserAuthentication(ulong.Parse(client.UserProfile.PlatformId));
    }

    [LoggerMessage(LogLevel.Information, "{userName} ({userId}) joined queue {queue}")]
    static partial void LogUsernameUseridJoinedQueueQueue(ILogger<ConnectionManager> logger, string userName, string userId, IQueue queue);

    [LoggerMessage(LogLevel.Information, "{UserInfoUsername} ({UserInfoUserId}) disconnected")]
    static partial void LogUserinfousernameUserinfouseridDisconnected(ILogger<ConnectionManager> logger, string UserInfoUsername, string UserInfoUserId);
}