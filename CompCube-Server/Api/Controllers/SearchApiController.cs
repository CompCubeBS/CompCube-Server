using CompCube_Models.Models.ClientData;
using CompCube_Server.Data;
using Microsoft.AspNetCore.Mvc;

namespace CompCube_Server.Api.Controllers;

public class SearchApiController(UserData userData) : ControllerBase
{
    [HttpGet("/api/search/players")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<UserProfileFull[]> SearchPlayers(string query, int count)
    {
        if (count <= 0)
            return BadRequest();
        
        count = Math.Clamp(count, 1, 10);
        
        var players = userData.Search(query, count);

        return players;
    }
}