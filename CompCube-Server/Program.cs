using CompCube_Server.Api.BeatSaver;
using CompCube_Server.Api.Controllers.Middleware;
using CompCube_Server.Config;
using CompCube_Server.Data;
using CompCube_Server.Discord;
using CompCube_Server.Discord.MapPooling.Voting;
using CompCube_Server.Gameplay.Match;
using CompCube_Server.Gameplay.Matchmaking;
using CompCube_Server.Interfaces;
using CompCube_Server.Networking.ServerStatus;
using CompCube_Server.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using NetCord.Hosting.Services;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Services.ComponentInteractions;

namespace CompCube_Server;

public class Program
{
    private static bool _useDiscordIntegration = false;
    
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder();

        _useDiscordIntegration = builder.Configuration.GetSection("Discord").GetValue<bool>("UseDiscordIntegration");
        
        InstallBindings(builder.Services);
        
        builder.Services.AddDbContext<DataContext>(options =>
        {
            options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
                npgOptions => {
                    npgOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);
                });
        });
        
        if (_useDiscordIntegration)
            builder.Services.AddDiscordGateway(options => options.Intents = GatewayIntents.All).AddApplicationCommands().AddComponentInteractions<ButtonInteraction, ButtonInteractionContext>().AddComponentInteractions<ModalInteraction, ModalInteractionContext>().AddGatewayHandlers(typeof(Program).Assembly);

        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "BeatKhanaTokenScheme";
            options.DefaultChallengeScheme = "BeatKhanaTokenScheme";
        }).AddScheme<AuthenticationSchemeOptions, TokenHandler>("BeatKhanaTokenScheme",
            options =>
            {
            });
        
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("RequirePooler", policy =>
            {
                policy.Requirements.Add(new PermissionCheck("role:pooler"));
            })
            .AddPolicy("RequireModerator", policy =>
            {
                policy.Requirements.Add(new PermissionCheck("role:moderator"));
            })
            .AddPolicy("RequireDev", policy =>
            {
                policy.Requirements.Add(new PermissionCheck("role:dev"));
            })
            .AddPolicy("RequireAdmin", policy =>
            {
                policy.Requirements.Add(new PermissionCheck("role:admin"));
            });
        
        builder.Services.AddControllers().AddNewtonsoftJson();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        
        var s3 = builder.Configuration.GetSection("S3");
        
        var accessKey = s3.GetValue<string>("AccessKey") ?? throw new Exception("Access key not present in config!");
        var secretKey = s3.GetValue<string>("SecretKey") ?? throw new Exception("Secret key not present in config!");
        var endpoint =  s3.GetValue<string>("Endpoint") ?? throw new Exception("Endpoint not present in config!");
        
        builder.AddSeaweedFSS3Client("replays", configureSettings: settings =>
        {
            settings.AccessKey = accessKey;
            settings.SecretKey = secretKey;
            settings.Endpoint = new Uri(endpoint);
        });

        var webSocketPort = builder.Configuration.GetSection("Gameplay").GetValue("WebsocketListeningPort", -1);

        if (webSocketPort == -1)
        {
            Console.WriteLine("No websocket port configured. Defaulting to 8008");
            webSocketPort = 8008;
        }
        
        var apiPort = builder.Configuration.GetSection("Gameplay").GetValue("ApiListeningPort", -1);

        if (apiPort == -1)
        {
            Console.WriteLine("No API port configured. Defaulting to 7198");
            apiPort = 7198;
        }

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ListenAnyIP(webSocketPort);
            options.ListenAnyIP(apiPort);
        });
        
        var host = builder.Build();
        
        host.UseSwagger();
        host.UseSwaggerUI();

        host.UseAuthentication();
        host.UseAuthorization();

        // host.UseHttpsRedirection();
        host.MapControllers();

        if (_useDiscordIntegration)
        {
            host.AddModules(typeof(Program).Assembly);
        }
        
        var connectionManager = host.Services.GetRequiredService<ConnectionManager>();
        if (_useDiscordIntegration)
            host.Services.GetRequiredService<ForumChecker>();

        host.UseWebSockets(new WebSocketOptions
        {
            KeepAliveInterval = TimeSpan.FromSeconds(7),
            KeepAliveTimeout = TimeSpan.FromSeconds(7),
        });
        
        host.Run();
    }
        
    private static void InstallBindings(IServiceCollection services)
    {
        services.AddSingleton<ConfigHelper>();

        services.AddSingleton<UserData>();
        services.AddSingleton<BeatmapPoolData>();
        services.AddSingleton<AuthData>();
        services.AddSingleton<BeatmapQueueData>();
        services.AddSingleton<UserFlairData>();
        services.AddSingleton<MatchData>();
        services.AddSingleton<ScoresData>();

        services.AddSingleton<ReplayStorageService>();
        
        services.AddSingleton<ServerStatusManager>();
        
        services.AddSingleton<ConnectionManager>();
        services.AddSingleton<TimeoutManager>();

        services.AddSingleton<GameMatchFactory>();
        services.AddSingleton<ClientFactory>();
        
        services.AddSingleton<QueueManager>();
        
        services.AddSingleton<IQueue, DebugQueue>();
        services.AddSingleton<IQueue, StandardCasualQueue>();
        services.AddSingleton<IQueue, StandardCompetitiveQueue>();

        services.AddSingleton<BeatSaverService>();
        services.AddSingleton<BeatKhanaService>();
        
        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
        
        if (_useDiscordIntegration)
            services.AddSingleton<IAuditLog, AuditLog>();
        else
            services.AddSingleton<IAuditLog, DummyAuditLog>();
        

        if (!_useDiscordIntegration) 
            return;
        
        services.AddSingleton<DiscordConfigHelper>();
        services.AddSingleton<MapVoteHelper>();
        services.AddSingleton<ForumChecker>();
        services.AddSingleton<MapLog>();
    }
}