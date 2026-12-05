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

    [HttpGet("/api/match/{guid}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public ActionResult<MatchInfoDTO> GetMatchByGuid(string guid)
    {
        var match = matchData.GetMatch(guid);

        if (match == null)
            return NotFound();

        return match;
    }
}