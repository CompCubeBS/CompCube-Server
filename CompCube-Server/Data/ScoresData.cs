using CompCube_Models.Models.Map;
using CompCube_Models.Models.Match;

namespace CompCube_Server.Data;

public class ScoresData(IServiceScopeFactory scopeFactory)
{
    public void AddScoreData(string scoreOwnerPlatformId, Score score, CCBeatmapData beatmapData)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var owner = context.Users.Single(i => i.PlatformId == scoreOwnerPlatformId);
        var beatmap = context.Beatmaps.Single(i => i.Guid == beatmapData.Guid);

        context.Scores.Add(new Schema.Score
        {
            Guid = Guid.NewGuid().ToString(),
            Beatmap = beatmap,
            Points = score.Points,
            Misses = score.Misses,
            FullCombo = score.FullCombo,
            ProMode = score.ProMode,
            RelativeScore = score.RelativeScore,
            Owner = owner,
        });
    }
}