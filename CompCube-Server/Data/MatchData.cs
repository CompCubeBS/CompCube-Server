using CompCube_Models.Models.ClientData;
using CompCube_Server.Data.Schema;
using CompCube_Server.Gameplay.Match.MatchDataStorage;
using Microsoft.EntityFrameworkCore;

namespace CompCube_Server.Data;

public class MatchData(IServiceScopeFactory serviceScopeFactory, ScoresData scoresData)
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
        
        var match = context.MatchData.Include(p => p.RedPlayer).Include(p => p.BluePlayer).Single(i => i.Guid == round.MatchGuid);
        var beatmap = context.Beatmaps.Single(i => i.Guid == round.Beatmap.Guid);

        var redScore = context.Scores.Add(new Score
        {
            Guid = Guid.NewGuid().ToString(),
            Beatmap = beatmap,
            Points = round.RedScore.Points,
            Misses = round.RedScore.Misses,
            FullCombo = round.RedScore.FullCombo,
            RelativeScore = round.RedScore.RelativeScore,
            ProMode = round.RedScore.ProMode,
            Owner = match.RedPlayer,
        });
        
        var blueScore = context.Scores.Add(new Score
        {
            Guid = Guid.NewGuid().ToString(),
            Beatmap = beatmap,
            Points = round.BlueScore.Points,
            Misses = round.BlueScore.Misses,
            FullCombo = round.BlueScore.FullCombo,
            RelativeScore = round.BlueScore.RelativeScore,
            ProMode = round.BlueScore.ProMode,
            Owner = match.BluePlayer,
        });

        context.MatchRounds.Add(new MatchRound
        {
            Guid = Guid.NewGuid().ToString(),
            RoundNumber = round.RoundNumber,
            IsRedPick = round.IsRedPick,
            IsReplay = round.IsReplay,
            DamageMultiplier = round.DamageMultiplier,
            RedHealthPostRound = round.RedHealthPostRound,
            BlueHealthPostRound = round.BlueHealthPostRound,
            PickedMap = beatmap,
            Match = match,
            RedScore = redScore.Entity,
            BlueScore = blueScore.Entity,
        });

        context.SaveChanges();
    }

    public void FinalizeMatchInfo(string matchGuid, int eloTransfer, bool prematureMatchEnd)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var match = context.MatchData.Single(i => i.Guid == matchGuid);
        
        match.EloTransfer = eloTransfer;
        match.Unfinished = prematureMatchEnd;

        context.SaveChanges();
    }
}