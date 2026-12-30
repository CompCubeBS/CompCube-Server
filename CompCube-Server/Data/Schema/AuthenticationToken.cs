using System.ComponentModel.DataAnnotations;
using CompCube_Server.Interfaces;

namespace CompCube_Server.Data.Schema;

public class AuthenticationToken
{
    [Key]
    [MaxLength(64)]
    public required string StateHash { get; set; }
    
    public required ulong PlatformId { get; set; }
    
    public required AuthenticationContext.AuthenticationProvider Platform { get; set; }
    
    [Required]
    public required string ReturnTo { get; set; }
    
    [Required]
    public required DateTime ExpiresAt { get; set; }

    public DateTime? ConsumedAt { get; set; } = null;
    
    [Required]
    public required DateTime CreatedAt { get; set; }
}