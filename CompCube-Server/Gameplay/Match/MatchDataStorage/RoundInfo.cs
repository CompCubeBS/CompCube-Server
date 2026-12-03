using CompCube_Models.Models.ClientData;
using CompCube_Models.Models.Map;
using CompCube_Models.Models.Match;

namespace CompCube_Server.Gameplay.Match.MatchDataStorage;

public record RoundInfo(
    string matchGuid,
    int roundNumber, 
    bool isRedPick,
    CCBeatmapData beatmap, 
    bool isReplay, 
    float damageMultiplier,
    Score redScore,
    Score blueScore,
    float redHealthPostRound,
    float blueHealthPostRound);

public class RoundInfoBuilder
{
    
}