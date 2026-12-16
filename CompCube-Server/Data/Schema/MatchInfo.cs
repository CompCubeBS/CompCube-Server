using System.ComponentModel.DataAnnotations;

namespace CompCube_Server.Data.Schema;

public class MatchInfo
{
    [Key]
    [Required]
    [MaxLength(36)]
    public required string Guid { get; set; }
    
    [Required]
    [MaxLength(36)]
    public string RedPlayerGuid { get; set; }

    [Required] 
    [MaxLength(36)] 
    public string BluePlayerGuid { get; set; }
    
    public bool? Unfinished { get; set; }
    
    public int? EloTransfer { get; set; }
    
    [Required]
    public required MatchHand RedPlayerHand { get; set; }
    
    [MaxLength(36)]
    [Required]
    public string RedPlayerHandGuid { get; set; }
    
    [Required]
    public required MatchHand BluePlayerHand { get; set; }
    
    [MaxLength(36)]
    [Required]
    public string BluePlayerHandGuid { get; set; }
    
    [Required]
    public required DateTimeOffset StartTime { get; set; }

    public List<MatchRound> Rounds { get; set; } = [];
    
    public required User RedPlayer { get; set; }
    
    public required User BluePlayer { get; set; }
}