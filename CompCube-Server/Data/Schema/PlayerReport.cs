using System.ComponentModel.DataAnnotations;

namespace CompCube_Server.Data.Schema;

public class PlayerReport
{
    [MaxLength(36)]
    [Key]
    public required string Guid { get; set; }
    
    [MaxLength(36)]
    public string ReporterGuid { get; set; }
    
    public required User Reporter { get; set; }
    
    [MaxLength(36)]
    public string TargetGuid { get; set; }
    
    public required User Target { get; set; }
    
    [Required]
    public required DateTimeOffset Timestamp { get; set; }
    
    [Required]
    [MaxLength(36)]
    public required string Source { get; set; }
    
    [MaxLength(64)]
    public required string Reason { get; set; }
    
    [MaxLength(36)]
    public string? AssociatedMatchGuid { get; set; }
    
    public MatchInfo? AssociatedMatch { get; set; }
    
    public required ReportActionStatus Status { get; set; }

    public enum ReportActionStatus
    {
        ActionTaken,
        NoActionTaken,
        Unresolved
    }
}