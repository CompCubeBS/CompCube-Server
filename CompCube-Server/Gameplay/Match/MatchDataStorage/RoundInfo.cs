using CompCube_Models.Models.ClientData;
using CompCube_Models.Models.Map;
using CompCube_Models.Models.Match;

namespace CompCube_Server.Gameplay.Match.MatchDataStorage;

public record RoundInfo(int roundNumber, 
    bool isRedPick,
    CCBeatmapData beatmap, 
    bool isReplay, 
    float damageMultiplier,
    Score redScore,
    Score blueScore);

public class RoundInfoBuilder
{
    
}