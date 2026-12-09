using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CompCube_Server.Data.Schema;

[Index(nameof(PlatformId), IsUnique = true)]
public class User
{
    [Key]
    [MaxLength(36)]
    public required string Guid { get; set; }

    [MaxLength(60)]
    public string? BeatKhanaId { get; set; } = null;
    
    [Required]
    [MaxLength(50)]
    public required string PlatformId { get; set; }
    
    [Required]
    [MaxLength(50)]
    public required string Username { get; set; }

    [Required]
    [MaxLength(128)]
    public required string AvatarUrl { get; set; } = "https://cdn.scoresaber.com/avatars/oculus.png?v=1781213201";

    [Required]
    public bool Banned { get; set; } = false;
    
    [Required]
    [MaxLength(16)]
    public required string Country { get; set; }

    [Required]
    public List<UserFlair> Flairs { get; set; } = [];
    
    [Required]
    public List<Score> Scores { get; set; } = [];
    
    [Required]
    public List<CompetetiveStatistics> CompetetiveStatistics { get; set; } = [];
    
    [Required]
    public required List<string> Permissions { get; set; } = [];
    
    [Required]
    public required DateTimeOffset Created { get; set; }
    
    public List<MatchInfo> MatchesAsBlue { get; set; } = [];
    
    public List<MatchInfo> MatchesAsRed { get; set; } = [];
    
    [Required]
    public required DateTimeOffset Updated { get; set; }

    public required DateTimeOffset? LastPlayed { get; set; } = null;
}