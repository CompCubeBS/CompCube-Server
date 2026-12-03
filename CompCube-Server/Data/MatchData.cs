using CompCube_Models.Models.ClientData;
using CompCube_Server.Data.Schema;
using CompCube_Server.Gameplay.Match.MatchDataStorage;

namespace CompCube_Server.Data;

public class MatchData(IServiceScopeFactory serviceScopeFactory)
{
    public MatchProgressionDataHelper CreateInitialMatchData(UserProfile red, UserProfile blue)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var redUserModel = context.Users.Single(i => i.PlatformId == red.PlatformId);
        var blueUserModel = context.Users.Single(i => i.PlatformId == blue.PlatformId);

        var guid = Guid.NewGuid().ToString();

        var matchInfo = new MatchInfo
        {
            Guid = guid,
            RedPlayer = redUserModel,
            BluePlayer = blueUserModel,
        };

        context.MatchData.Add(matchInfo);

        context.SaveChanges();

        return new MatchProgressionDataHelper(this, guid);
    }

    public void AddRound(RoundInfo round)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var match = context.MatchData.Single(i => i.Guid == round.matchGuid);
        var beatmap = context.Beatmaps.Single(i => i.Guid == round.beatmap.Guid);

        context.MatchRounds.Add(new MatchRound
        {
            Guid = Guid.NewGuid()
                .ToString(),
            RoundNumber = round.roundNumber,
            IsRedPick = round.isRedPick,
            IsReplay = round.isReplay,
            DamageMultiplier = round.damageMultiplier,
            RedHealthPostRound = round.redHealthPostRound,
            BlueHealthPostRound = round.blueHealthPostRound,
            PickedMap = beatmap,
            Match = match,
            RedScore = null, //TODO: implement
            BlueScore = null,
        });
    }
}