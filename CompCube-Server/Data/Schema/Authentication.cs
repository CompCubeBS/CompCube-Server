using System.ComponentModel.DataAnnotations;
using CompCube_Server.Interfaces;

namespace CompCube_Server.Data.Schema;

public class Authentication
{
    [Key]
    [MaxLength(256)]
    public required string TokenHash { get; set; }
    
    [MaxLength(20)]
    public required ulong PlatformId { get; set; }
    
    public required AuthenticationContext.AuthenticationProvider Platform { get; set; }
    
    public required bool Invalidated { get; set; }
}