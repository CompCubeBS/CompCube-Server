using CompCube_Server.Data;
using CompCube_Server.Data.Schema;
using CompCube_Server.Models.CompCube_Models.Models.Report;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompCube_Server.Api.Controllers;

public class ReportsApiController(PlayerReports reports, UserData userData) : ControllerBase
{
    [HttpGet("/api/reports/unresolved")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [Authorize(Policy = "RequireModerator")]
    public ActionResult<PlayerReportDTO[]> GetUnresolved() => reports.GetUnresolved();

    [HttpGet("/api/reports/{guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Authorize(Policy = "RequireModerator")]
    public ActionResult<PlayerReportDTO> GetReportByGuid(string guid)
    {
        var report = reports.GetReport(guid);

        if (report == null)
            return NotFound();
        
        return report;
    }

    [HttpPatch("/api/reports/{guid}/resolve")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [Authorize(Policy = "RequireModerator")]
    public ActionResult<PlayerReportDTO> ResolveReport(string guid, string resolution)
    {
        if (resolution is not "actionTaken" && resolution is not "noActionTaken")
            return BadRequest();

        var report = reports.ResolveReport(guid,
            resolution is "actionTaken"
                ? PlayerReportDTO.ReportActionStatus.ActionTaken
                : PlayerReportDTO.ReportActionStatus.NoActionTaken);

        if (report == null)
            return NotFound();

        return report;
    }

    [HttpPost("/api/reports/reportPlayer")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [Authorize]
    public ActionResult<PlayerReportDTO> ReportPlayer(string targetPlatformId, string source, string reason, string? associatedMatchGuid)
    {
        var reporterPlatformId = User.Claims.Single(i => i.Type == "platformId").Value;

        var reporter = userData.GetFullUserProfileByPlatformId(reporterPlatformId);

        if (reporter == null)
            return Unauthorized();

        var target = userData.GetFullUserProfileByPlatformId(targetPlatformId);
        
        if (target == null)
            return NotFound();
        
        if (source != "plugin" && source != "website")
            return BadRequest();

        var report = reports.AddPlayerReport(reporter.Guid, target.Guid, source, reason, associatedMatchGuid);
        return Ok(report);
    }
    
}