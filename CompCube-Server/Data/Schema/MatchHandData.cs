using System.ComponentModel.DataAnnotations;

namespace CompCube_Server.Data.Schema;

public class MatchHandData
{
    [Key]
    [Required]
    [MaxLength(36)]
    public string Guid { get; set; }

    [Required] 
    public List<Beatmap> InitialCards { get; set; } = [];

    [Required] 
    public List<Beatmap> FinalCards { get; set; } = [];
}