using CompCube_Models.Models.Match;
using CompCube_Server.Data;
using CompCube_Server.Data.Schema;
using Microsoft.AspNetCore.Mvc;

namespace CompCube_Server.Api.Controllers;

public class MatchApiController(MatchData matchData) : ControllerBase
{
    [HttpGet("/api/match/recent")]
    public ActionResult<MatchInfoDTO> GetRecentMatches(int count)
    {
        var recents = 
        
        count = Math.Min(count);
    }
}