using CompCube_Models.Models.Match;
using CompCube_Server.Data;
using CompCube_Server.Data.Schema;
using Microsoft.AspNetCore.Mvc;

namespace CompCube_Server.Api.Controllers;

public class MatchApiController(MatchData matchData) : ControllerBase
{
    [HttpGet("/api/match/recent")]
    [ProducesResponseType(200)]
    public ActionResult<MatchInfoDTO[]> GetRecentMatches(int count)
    {
        count = Math.Min(count, 15);
        
        var recents = matchData.GetRecentMatches(count);

        return Ok(recents);
    }
}