using System.ComponentModel.DataAnnotations;

namespace CompCube_Server.Data.Schema;

public class MatchRound
{
    [Key]
    [Required]
    [MaxLength(36)]
    public required string Guid { get; set; }
    
    [Required]
    [MaxLength(36)]
    public string MatchGuid { get; set; }
    
    [Required]
    public required int RoundNumber { get; set; }
    
    [Required]
    [MaxLength(36)]
    public string PickerGuid { get; set; }
    
    [Required]
    [MaxLength(36)]
    public string PickedMapGuid { get; set; }
    
    [Required]
    public required bool IsReplay { get; set; }
    
    [Required]
    public required float DamageMultiplier { get; set; }
    
    [Required]
    [MaxLength(36)]
    public string RedScoreGuid { get; set; }
    
    [Required]
    [MaxLength(36)]
    public string BlueScoreGuid { get; set; }
    
    [Required]
    public required float RedHealthPostRound { get; set; }
    
    [Required]
    public required float BlueHealthPostRound { get; set; }
    
    public required User Picker { get; set; }
    
    public required Beatmap PickedMap { get; set; }
    
    public required MatchData Match { get; set; }
    
    public required Score RedScore { get; set; }
    
    public required Score BlueScore { get; set; }
    
}