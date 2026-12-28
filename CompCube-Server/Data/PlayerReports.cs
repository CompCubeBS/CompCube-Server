using CompCube_Server.Data.Schema;
using CompCube_Server.Models.CompCube_Models.Models.Report;
using Microsoft.EntityFrameworkCore;

namespace CompCube_Server.Data;

public class PlayerReports(IServiceScopeFactory scopeFactory)
{
    public PlayerReportDTO AddPlayerReport(
        string reporterGuid, 
        string targetPlayerGuid, 
        string source,
        string reason,
        string? associatedMatchGuid)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var reporter = context.Users.Find(reporterGuid);
        
        var target = context.Users.Find(targetPlayerGuid);
        
        if (reporter == null)
            throw new Exception("Reported player not found");
        
        if (target == null)
            throw new Exception("Target player not found");

        var report = new PlayerReport
        {
            Guid = Guid.NewGuid()
                .ToString(),
            Timestamp = DateTimeOffset.UtcNow,
            Reason = reason,
            AssociatedMatchGuid = associatedMatchGuid,
            Status = PlayerReportDTO.ReportActionStatus.Unresolved,
            Reporter = reporter,
            Target = target,
            Source = source
        };
        
        context.PlayerReports.Add(report);
        context.SaveChanges();
        
        return ConvertFromModel(report);
    }

    public PlayerReportDTO? GetReport(string guid)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var report = context.PlayerReports.Find(guid);

        if (report == null)
            return null;
        
        return ConvertFromModel(report);
    }

    public PlayerReportDTO? ResolveReport(string guid, PlayerReportDTO.ReportActionStatus reportActionStatus)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var report = context.PlayerReports.Find(guid);

        if (report == null)
            return null;
        
        report.Status = reportActionStatus;
        context.SaveChanges();

        return ConvertFromModel(report);
    }

    public PlayerReportDTO[] GetUnresolved()
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        return context.PlayerReports.Where(i => i.Status == PlayerReportDTO.ReportActionStatus.Unresolved).AsEnumerable().Select(ConvertFromModel).ToArray();
    }

    public static PlayerReportDTO ConvertFromModel(PlayerReport report) => 
        new(report.Guid, report.ReporterGuid, report.TargetGuid, report.Timestamp, report.Source, report.Reason, report.AssociatedMatchGuid, report.Status);
}