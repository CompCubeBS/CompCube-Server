using CompCube_Models.Models.ClientData;
using CompCube_Models.Models.Map;
using CompCube_Models.Models.Match;

namespace CompCube_Server.Gameplay.Match.MatchDataStorage;

public record RoundInfo(
    string MatchGuid,
    int RoundNumber, 
    bool IsRedPick,
    CCBeatmapData Beatmap, 
    bool IsReplay, 
    float DamageMultiplier,
    string RedScoreGuid,
    string BlueScoreGuid,
    float RedHealthPostRound,
    float BlueHealthPostRound);

public class RoundInfoBuilder
{
    private string? MatchGuid;
    
    private int? RoundNumber;
    private bool? IsRedPick;

    private bool IsReplay = false;
    
    private CCBeatmapData? Beatmap;

    private float? WithDamageMultiplier;
    
    private string? RedScoreGuid;
    private string? BlueScoreGuid;
    
    public RoundInfo Build()
    {
        if (MatchGuid == null)
            throw new Exception("MatchGuid not initialized!");

        if (RoundNumber == null)
            throw new Exception("RoundNumber not intialized!");

        if (IsRedPick == null)
            throw new Exception("Picker not initialized!");
        
        if (Beatmap is null)
            throw new Exception("Beatmap not initialized!");

        if (RedScoreGuid == null || BlueScoreGuid == null)
            throw new Exception("One or more scores not initialized!");

        return new RoundInfo(MatchGuid, RoundNumber.Value, IsRedPick.Value, Beatmap, );
    }
}