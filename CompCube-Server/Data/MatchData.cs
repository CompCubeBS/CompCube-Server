using CompCube_Models.Models.ClientData;
using CompCube_Models.Models.Map;
using CompCube_Models.Models.Match;
using CompCube_Server.Config;
using CompCube_Server.Data.Schema;
using CompCube_Server.Gameplay.Match.MatchDataStorage;
using Microsoft.EntityFrameworkCore;
using Score = CompCube_Server.Data.Schema.Score;

namespace CompCube_Server.Data;

public class MatchData(IServiceScopeFactory serviceScopeFactory)
{
    public MatchProgressionDataHelper CreateInitialMatchData(UserProfile red, UserProfile blue, CCBeatmapData[] redInitialHand, CCBeatmapData[] blueInitialHand)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var redUserModel = context.Users.Single(i => i.PlatformId == red.PlatformId);
        var blueUserModel = context.Users.Single(i => i.PlatformId == blue.PlatformId);

        var guid = Guid.NewGuid().ToString();
        
        var redHandData = new MatchHand()
        {
            Guid = Guid.NewGuid().ToString(),
            InitialCards = redInitialHand.Select(i => context.Beatmaps.Single(j => j.Guid == i.Guid)).ToList(),
        };
        
        var blueHandData = new MatchHand()
        {
            Guid = Guid.NewGuid().ToString(),
            InitialCards = blueInitialHand.Select(i => context.Beatmaps.Find(i.Guid)!).ToList(),
        };
        
        context.MatchHands.Add(redHandData);
        context.MatchHands.Add(blueHandData);

        context.SaveChanges();

        var matchInfo = new MatchInfo
        {
            Guid = guid,
            StartTime = DateTimeOffset.UtcNow,
            RedPlayer = redUserModel,
            BluePlayer = blueUserModel,
            RedPlayerHand = redHandData,
            BluePlayerHand = blueHandData,
        };

        context.MatchData.Add(matchInfo);

        context.SaveChanges();

        return new MatchProgressionDataHelper(this, guid);
    }

    public void SubmitHandDataPostDiscard(string matchGuid, CCBeatmapData[] redHand, CCBeatmapData[] blueHand)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;

        var match = context.MatchData
            .Include(i => i.RedPlayerHand).ThenInclude(j => j!.FinalCards)
            .Include(i => i.BluePlayerHand).ThenInclude(j => j!.FinalCards)
            .Single(i => i.Guid == matchGuid);
        
        match.RedPlayerHand?.FinalCards = redHand.Select(i => context.Beatmaps.Find(i.Guid)).ToList()!;
        match.BluePlayerHand?.FinalCards = blueHand.Select(i => context.Beatmaps.Find(i.Guid)).ToList()!;
        
        context.SaveChanges();
    }

    public MatchInfoDTO[] GetPlayerRecentMatches(string platformId)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;

        var matches = GetMatchInfoQuery(context)
            .Where(i => i.BluePlayer.PlatformId == platformId || i.RedPlayer.PlatformId == platformId)
            .OrderByDescending(i => i.StartTime)
            .Select(i => GetMatchInfoDTOFromModel(i, context, scope.ServiceProvider.GetService<ConfigHelper>()));

        return matches.ToArray()!;
    }

    public MatchInfoDTO[] GetMatchesByLargestUserEloGain(string platformId)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;

        var matches = GetMatchInfoQuery(context).OrderByDescending(i => i.EloTransfer).ThenByDescending(i => i.StartTime).Where(i =>
            i.RedPlayer.PlatformId == platformId || i.BluePlayer.PlatformId == platformId).Select(i =>
            GetMatchInfoDTOFromModel(i, context, scope.ServiceProvider.GetService<ConfigHelper>()!)).ToArray();

        // what
        var wonMatches = matches.Where(i =>
            (i!.redUserProfile.PlatformId == platformId && i.rounds.LastOrDefault() != null &&
             i.rounds.Last().redHealthPostRound > i.rounds.Last().blueHealthPostRound) ||
            (i.blueUserProfile.PlatformId == platformId && i.rounds.LastOrDefault() != null &&
             i.rounds.Last().blueHealthPostRound > i.rounds.Last().redHealthPostRound));


        return wonMatches.ToArray()!;
    }

    public MatchInfoDTO[] GetRecentMatches(int count)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;

        var matches = GetMatchInfoQuery(context)
            .OrderByDescending(i => i.StartTime)
            .Take(count)
            .Select(i => GetMatchInfoDTOFromModel(i, context, scope.ServiceProvider.GetService<ConfigHelper>()!))
            .ToArray();

        return matches!;
    }

    private static IQueryable<MatchInfo> GetMatchInfoQuery(DataContext context)
    {
        var matches = context.MatchData
                .Include(p => p.Rounds)
                .ThenInclude(i => i.PickedMap)
                .Include(p => p.Rounds)
                .ThenInclude(p => p.RedScore)
                .Include(p => p.Rounds)
                .ThenInclude(p => p.BlueScore)
                .Include(p => p.RedPlayer)
                .ThenInclude(p => p.CompetetiveStatistics)
                .Include(p => p.BluePlayer)
                .Include(p => p.RedPlayerHand)
                .ThenInclude(p => p!.InitialCards)
                .Include(p => p.RedPlayerHand)
                .ThenInclude(p => p!.FinalCards)
                .Include(p => p.BluePlayerHand)
                .ThenInclude(p => p!.InitialCards)
                .Include(p => p.BluePlayerHand)
                .ThenInclude(p => p!.FinalCards);
        
        return matches.Where(i => i.EloTransfer != null && i.Unfinished != null);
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

    public MatchInfoDTO? GetMatch(string matchGuid)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var match = GetMatchInfoQuery(context).SingleOrDefault(i => i.Guid == matchGuid);

        if (match?.EloTransfer == null || match.Unfinished == null)
            return null;
        
        return GetMatchInfoDTOFromModel(match, context, scope.ServiceProvider.GetService<ConfigHelper>()!);
    }

    private static MatchInfoDTO? GetMatchInfoDTOFromModel(MatchInfo matchInfo, DataContext context, ConfigHelper configHelper)
    {
        if (matchInfo.EloTransfer == null || matchInfo.Unfinished == null)
            return null;
        
        return new MatchInfoDTO(
            matchInfo.Guid,
            UserData.GetFullUserProfileFromModel(matchInfo.RedPlayer, context, configHelper),
            UserData.GetFullUserProfileFromModel(matchInfo.BluePlayer, context, configHelper),
            new MatchHandDTO(matchInfo.RedPlayerHand!.InitialCards.Select(BeatmapPoolData.GetBeatmapInfoFromDTO).ToArray(), matchInfo.RedPlayerHand.FinalCards?.Select(BeatmapPoolData.GetBeatmapInfoFromDTO).ToArray()),
            new MatchHandDTO(matchInfo.BluePlayerHand!.InitialCards.Select(BeatmapPoolData.GetBeatmapInfoFromDTO).ToArray(), matchInfo.BluePlayerHand.FinalCards?.Select(BeatmapPoolData.GetBeatmapInfoFromDTO).ToArray()),
            matchInfo.Unfinished!.Value,
            matchInfo.EloTransfer!.Value,
            matchInfo.StartTime,
            matchInfo.Rounds.Select(i => GetRoundInfoDTOFromModel(i, context)).OrderBy(p => p.roundNumber).ThenBy(p => p.isReplay).ToArray()
        );
    }

    private static RoundInfoDTO GetRoundInfoDTOFromModel(MatchRound roundInfo, DataContext context) => new RoundInfoDTO(
        roundInfo.RoundNumber,
        roundInfo.IsRedPick,
        BeatmapPoolData.GetBeatmapInfoFromDTO(roundInfo.PickedMap),
        roundInfo.IsReplay,
        roundInfo.DamageMultiplier,
        ScoresData.GetDTOFromModel(roundInfo.RedScore),
        ScoresData.GetDTOFromModel(roundInfo.BlueScore),
        roundInfo.RedHealthPostRound,
        roundInfo.BlueHealthPostRound
    );
}