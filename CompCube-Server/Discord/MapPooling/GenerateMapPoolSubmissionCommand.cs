using NetCord;
using NetCord.Rest;
using NetCord.Services;
using NetCord.Services.ApplicationCommands;
using NetCord.Services.Commands;
using NetCord.Services.ComponentInteractions;

namespace CompCube_Server.Discord.MapPooling;

public class GenerateMapPoolSubmissionCommand() : ApplicationCommandModule<ApplicationCommandContext>
{
    [SlashCommand("createmapsubmissionmessage", "Create a new map submission message", DefaultGuildPermissions = Permissions.Administrator)]
    public InteractionMessageProperties CreateMapSubmissionMessage(string message)
    {
        return new InteractionMessageProperties()
        {
            Embeds =
            [
                new EmbedProperties
                {
                    Title = "Pool Submission",
                    Description = message,
                }
            ],
            Components =
            [
                new ActionRowProperties()
                {
                    new ButtonProperties("submitMapFromBeatSaverButton", "Submit from BeatSaver", ButtonStyle.Primary)
                }
            ]
        };
    }
}