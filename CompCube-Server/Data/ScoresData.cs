using CompCube_Models.Models.Map;
using CompCube_Models.Models.Match;

namespace CompCube_Server.Data;

public class ScoresData(IServiceScopeFactory scopeFactory)
{
    public string AddScoreData(string scoreOwnerPlatformId, Score score, CCBeatmapData beatmapData)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var owner = context.Users.Single(i => i.PlatformId == scoreOwnerPlatformId);
        var beatmap = context.Beatmaps.Single(i => i.Guid == beatmapData.Guid);

        var guid = Guid.NewGuid().ToString();
        
        context.Scores.Add(new Schema.Score
        {
            Guid = guid,
            Beatmap = beatmap,
            Points = score.Points,
            Misses = score.Misses,
            FullCombo = score.FullCombo,
            ProMode = score.ProMode,
            RelativeScore = score.RelativeScore,
            Owner = owner,
        });

        context.SaveChanges();

        return guid;
    }

    public static Score GetDTOFromModel(Schema.Score score) => new Score(score.Points, score.RelativeScore,
        score.ProMode, score.Misses, score.FullCombo);
}