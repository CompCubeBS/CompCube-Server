using CompCube_Models.Models.Map;
using CompCube_Server.Data;

namespace CompCube_Server.Gameplay.Match.MatchDataStorage;

public class MatchProgressionDataHelper(MatchData matchData, string matchGuid)
{
    public string MatchGuid => matchGuid;

    private readonly List<RoundInfo> _rounds = [];

    private void SubmitFinalHandData(CCBeatmapData[] red, CCBeatmapData[] blue) => matchData.SubmitHandDataPostDiscard(matchGuid, red, blue);

    public void AddRound(RoundInfo roundInfo)
    {
        if (_rounds.Any(i => i.RoundNumber == roundInfo.RoundNumber) && !roundInfo.IsReplay)
            throw new Exception("Round already exists!");
        
        _rounds.Add(roundInfo);
        
        matchData.AddRound(roundInfo);
    }

    public void FinalizeMatch(bool premature, int eloTransfer) =>
        matchData.FinalizeMatchInfo(matchGuid, eloTransfer, premature);

    public RoundInfoBuilder GetNewBuilder() => new(MatchGuid);
}