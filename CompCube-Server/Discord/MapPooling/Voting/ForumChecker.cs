using CompCube_Server.Data;
using CompCube_Server.Data.Schema;
using NetCord;
using NetCord.Rest;

namespace CompCube_Server.Discord.MapPooling.Voting;

public class ForumChecker
{
    private readonly RestClient _restClient;
    private readonly DiscordConfigHelper _configHelper;
    private readonly MapVoteHelper _mapVoteHelper;
    private readonly ILogger<ForumChecker> _logger;
    private readonly MapLog _mapLog;
    private readonly BeatmapQueueData _beatmapQueueData;

    public ForumChecker(RestClient restClient, DiscordConfigHelper configHelper, MapVoteHelper mapVoteHelper, ILogger<ForumChecker> logger, MapLog mapLog, BeatmapQueueData beatmapQueueData)
    {
        _restClient = restClient;
        _configHelper = configHelper;
        _mapVoteHelper = mapVoteHelper;
        _logger = logger;
        _mapLog = mapLog;
        _beatmapQueueData = beatmapQueueData;

        // Console.WriteLine("started");
        
        Task.Factory.StartNew(CheckMaps, TaskCreationOptions.LongRunning);
    }

    private async Task CheckMaps()
    {
        while (true)
        {
            try
            {
                var allUnacceptedBeatmaps = _beatmapQueueData.GetAllBeatmapsWithoutVerdict();

                foreach (var beatmap in allUnacceptedBeatmaps)
                    await CheckBeatmap(beatmap);

                await Task.Delay(new TimeSpan(1, 0, 0));
            }
            catch (Exception e)
            {
                _logger.LogError(e.ToString());
            }
        }
    }

    private async Task CheckBeatmap(PooledBeatmap beatmap)
    {
        var thread = (await _restClient.GetActiveGuildThreadsAsync(_configHelper.GuildId)).FirstOrDefault(i => i.Id == beatmap.ThreadId);

        if (thread == null)
        {
            _logger.LogWarning("No active thread found for this map! Skipping...");
            return;
        }
        
        if (beatmap.DateAdded.AddDays(7) > DateTime.UtcNow)
            return;
        
        var voteState = await _mapVoteHelper.GetVotesFromThread(thread.Id);
        
        if (beatmap.DateAdded.AddDays(14) <= DateTime.UtcNow)
        {
            await DenyMap(thread, beatmap, voteState, true);
            return;
        }

        if (voteState.Downvotes.Count >= 3)
        {
            await DenyMap(thread, beatmap, voteState);
            return;
        }

        if (voteState.Upvotes.Count >= 3)
            await AcceptMap(thread, beatmap, voteState);
    }

    public async Task AcceptMap(GuildThread forumThread, PooledBeatmap beatmap, MapThreadUpvotes voteState)
    {
        await _mapLog.LogQueuedBeatmap(forumThread);
        
        await forumThread.SendMessageAsync(new MessageProperties()
            {
                Embeds = [
                    new EmbedProperties()
                    {
                        Description = $"✅ This map has been accepted with {voteState.Upvotes.Count} upvotes and {voteState.Downvotes.Count} downvotes."
                    }
                ]
            });

        await forumThread.ModifyAsync(options =>
            options.WithName($"[✅] {forumThread.Name}").WithArchived().WithLocked()); // .WithAppliedTags([acceptedTag.Id]));

        await _beatmapQueueData.SetVerdict(beatmap.Guid, PooledBeatmap.AcceptanceStatus.Accepted);
    }

    public async Task DenyMap(GuildThread forumThread, PooledBeatmap beatmap, MapThreadUpvotes voteState, bool inactivity = false)
    {
        _logger.LogInformation("hello");
        
        await _mapLog.LogDeniedBeatmap(forumThread, inactivity);
        
        await forumThread.SendMessageAsync(new MessageProperties()
            {
                Embeds = [
                    new EmbedProperties()
                    {
                        Description = $"{(inactivity ? "💤" : "❌")} This map has been denied with {voteState.Upvotes.Count} upvotes and {voteState.Downvotes.Count} downvotes{(inactivity ? " for inactivity" : "")}."
                    }
                ]
            });
        
        await forumThread.ModifyAsync(options => options.WithName($"[{(inactivity ? "💤" : "❌")}] {forumThread.Name}").WithArchived().WithLocked());
        
        await _beatmapQueueData.SetVerdict(beatmap.Guid, PooledBeatmap.AcceptanceStatus.Denied);
    }
}