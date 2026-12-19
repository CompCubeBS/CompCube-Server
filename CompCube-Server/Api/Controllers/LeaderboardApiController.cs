using CompCube_Models.Models.ClientData;
using CompCube_Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompCube_Server.Api.Controllers;

[ApiController]
[AllowAnonymous]
public class LeaderboardApiController(UserData userData) : ControllerBase
{
    [HttpGet("api/leaderboard/range/")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<UserProfile[]> GetLeaderboardRange(int start, int range, string? countryFilter = null)
    {
        var countryFilterArray = string.IsNullOrWhiteSpace(countryFilter)
            ? null
            : countryFilter
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(c => c.Equals("not set", StringComparison.OrdinalIgnoreCase) ? "" : c.ToUpperInvariant())
                .ToArray();
        return userData.GetLeaderboardRange(start, range, -1, countryFilterArray).ToArray();
    }
        

    [HttpGet("/api/leaderboard/aroundUser/{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<UserProfile[]> GetAroundUser(string userId)
    {
        var aroundUser = userData.GetAroundUser(userId);

        if (aroundUser == null)
            return NotFound();

        return aroundUser.ToArray();
    }
}