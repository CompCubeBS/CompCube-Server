using System.ComponentModel.DataAnnotations;

namespace CompCube_Server.Data.Schema;

public class MatchHand
{
    [Key]
    [Required]
    [MaxLength(36)]
    public required string Guid { get; set; }

    [Required] 
    public required List<Beatmap> InitialCards { get; set; } = [];

    [Required] 
    public required List<Beatmap> FinalCards { get; set; } = [];
    
    [Required]
    public required MatchInfo Match { get; set; }
    
    [MaxLength(36)]
    [Required]
    public string MatchGuid { get; set; }
}