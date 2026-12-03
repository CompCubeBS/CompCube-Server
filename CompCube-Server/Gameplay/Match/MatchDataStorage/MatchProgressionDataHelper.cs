using CompCube_Server.Data;

namespace CompCube_Server.Gameplay.Match.MatchDataStorage;

public class MatchProgressionDataHelper(MatchData matchData, string matchGuid)
{
    public string MatchGuid => matchGuid;

    public void AddRound(RoundInfo roundInfo)
    {
        
    }
}