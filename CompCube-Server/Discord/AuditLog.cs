using CompCube_Server.Interfaces;
using NetCord;
using NetCord.Rest;

namespace CompCube_Server.Discord;

public class AuditLog(RestClient client, DiscordConfigHelper discordConfigHelper, ILogger<AuditLog> logger) : IAuditLog
{
    public void Log(string text)
    {
        try
        {
            LogInternal(text);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Failed to log audit event");
        }
    }

    private async Task LogInternal(string text)
    {
        var channel = (TextChannel) await client.GetChannelAsync(discordConfigHelper.AuditLogChannel);

        await channel.SendMessageAsync(text);
    }
}

public class DummyAuditLog : IAuditLog
{
    public void Log(string text){}
}