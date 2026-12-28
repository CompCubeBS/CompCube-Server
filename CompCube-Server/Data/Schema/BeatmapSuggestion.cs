using System.ComponentModel.DataAnnotations;
using CompCube_Models.Models.Map;

namespace CompCube_Server.Data.Schema;

public class BeatmapSuggestion
{
    [Key]
    public required string Guid { get; set; }
    
    public string SuggesterGuid { get; set; }
    
    public required User Suggester { get; set; }
    
    public required string BeatmapHash { get; set; }
    
    public required CCBeatmapData.DifficultyType BeatmapDifficulty { get; set; }
    
    public required CCBeatmapData.Category BeatmapCategory { get; set; }
    
    public required DateTimeOffset DateSuggested { get; set; }

    public required bool WasUsed { get; set; }
}