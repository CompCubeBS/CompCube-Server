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
    Score RedScore,
    Score BlueScore,
    float RedHealthPostRound,
    float BlueHealthPostRound);

public class RoundInfoBuilder(string matchGuid)
{
    private int? _roundNumber;
    private bool? _isRedPick;

    private bool _isReplay = false;
    
    private CCBeatmapData? _beatmap;

    private float? _damageMultiplier;
    
    private Score? _redScore;
    private Score? _blueScore;
    
    private float? _redHealthPostRound;
    private float? _blueHealthPostRound;

    public RoundInfoBuilder AsRedPick()
    {
        _isRedPick = true;

        return this;
    }

    public RoundInfoBuilder AsBluePick()
    {
        _isRedPick = false;

        return this;
    }

    public RoundInfoBuilder IsRedPick(bool isRedPick)
    {
        _isRedPick = isRedPick;

        return this;
    }

    public RoundInfoBuilder AsReplay()
    {
        _isReplay = true;

        return this;
    }

    public RoundInfoBuilder WithDamageMultiplier(float multiplier)
    {
        _damageMultiplier = multiplier;

        return this;
    }

    public RoundInfoBuilder WithRoundNumber(int roundNumber)
    {
        _roundNumber = roundNumber;

        return this;
    }

    public RoundInfoBuilder WithBeatmap(CCBeatmapData beatmap)
    {
        _beatmap = beatmap;

        return this;
    }

    public RoundInfoBuilder WithRedScore(Score redScore)
    {
        _redScore = redScore;

        return this;
    }

    public RoundInfoBuilder WithBlueScore(Score blueScore)
    {
        _blueScore = blueScore;

        return this;
    }

    public RoundInfoBuilder WithRedHealthPostRound(float redHealthPostRound)
    {
        _redHealthPostRound = redHealthPostRound;

        return this;
    }

    public RoundInfoBuilder WithBlueHealthPostRound(float blueHealthPostRound)
    {
        _blueHealthPostRound = blueHealthPostRound;

        return this;
    }
    
    public RoundInfo Build()
    {
        if (matchGuid == null)
            throw new Exception("MatchGuid not initialized!");

        if (_roundNumber == null)
            throw new Exception("RoundNumber not intialized!");

        if (_isRedPick == null)
            throw new Exception("Picker not initialized!");
        
        if (_beatmap is null)
            throw new Exception("Beatmap not initialized!");

        if (_redScore == null || _blueScore == null)
            throw new Exception("One or more scores not initialized!");
        
        if (_redHealthPostRound == null || _blueHealthPostRound == null)
            throw new Exception("Player health value(s) not initialized!");
        
        if (_damageMultiplier == null)
            throw new Exception("Damage multiplier not initialized!");

        return new RoundInfo(matchGuid, _roundNumber.Value, _isRedPick.Value, _beatmap, _isReplay, _damageMultiplier.Value, _redScore, _blueScore, _redHealthPostRound.Value, _blueHealthPostRound.Value);
    }
}