using System.ComponentModel.DataAnnotations;

namespace CompCube_Server.Data.Schema;

public class MatchHand
{
    [Key]
    [Required]
    [MaxLength(36)]
    public required string Guid { get; set; }

    public List<Beatmap> InitialCards { get; set; } = [];

    public List<Beatmap>? FinalCards { get; set; } = [];
}