using System.ComponentModel.DataAnnotations;
using CompCube_Server.Interfaces;

namespace CompCube_Server.Data.Schema;

public class RefreshToken
{
    [Key]
    [MaxLength(256)]
    public required string TokenHash { get; set; }
    
    public required ulong PlatformId { get; set; }
    
    public required DateTimeOffset DateIssued { get; set; }
    public required DateTimeOffset DateExpires { get; set; }
    public required DateTimeOffset? DateRevoked { get; set; } = null;
}