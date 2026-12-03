using System.ComponentModel.DataAnnotations;

namespace CompCube_Server.Data.Schema;

public class MatchData
{
    [Required]
    [MaxLength(36)]
    public required string Guid { get; set; }
    
    [Required]
    [MaxLength(36)]
    public string RedPlayerGuid { get; set; }

    [Required] 
    [MaxLength(36)] 
    public string BluePlayerGuid { get; set; }
    
    [Required]
    public bool Unfinished { get; set; }
    
    [Required]
    public required int EloTransfer { get; set; }

    public List<MatchRound> Rounds { get; set; } = [];
    
    public required User RedPlayer { get; set; }
    
    public required User BluePlayer { get; set; }
}