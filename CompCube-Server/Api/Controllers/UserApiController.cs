using CompCube_Models.Models.ClientData;
using CompCube_Models.Models.Match;
using CompCube_Server.Data;
using CompCube_Server.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SkiaSharp;

namespace CompCube_Server.Api.Controllers;

[ApiController]
public class UserApiController(UserData userData, MatchData matchData, IAuditLog auditLog) : ControllerBase
{
    private static readonly HttpClient HttpClient = new();

    [HttpGet("api/user/@me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [Authorize]
    public ActionResult<UserProfileFull> GetSelf()
    {
        var self = User.Claims.FirstOrDefault(c => c.Type == "platformId")?.Value;

        if (self == null)
            return Unauthorized();

        return GetUserByPlatformId(self);
    }
    
    [HttpGet("/api/user/id/{platformId}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [AllowAnonymous]
    public ActionResult<UserProfileFull> GetUserByPlatformId(string platformId)
    {
        var user = userData.GetFullUserProfileByPlatformId(platformId);
        
        if (user == null) 
            return NotFound();

        return user;
    }

    [HttpGet("/api/user/id/{platformId}/recentMatches")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<MatchInfoDTO[]> GetRecentMatches(string platformId, int start, int step)
    {
        var user = userData.GetFullUserProfileByPlatformId(platformId);

        if (user == null)
            return NotFound();

        // only allowed to send 10 matches at a time
        step = Math.Clamp(step, 1, 10);
        
        if (start < 0)
            return BadRequest();
        
        var matches = matchData.GetPlayerRecentMatches(platformId).Skip(start).Take(step);

        return matches.ToArray();
    }

    [HttpGet("/api/user/id/{platformId}/topMatches")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<MatchInfoDTO[]> GetTopMatches(string platformId, int start, int step)
    {
        var user = userData.GetFullUserProfileByPlatformId(platformId);
        
        if (user == null)
            return NotFound();
        
        step = Math.Clamp(step, 1, 10);

        if (start < 0)
            return BadRequest();
        
        return matchData.GetMatchesByLargestUserEloGain(platformId).Skip(start).Take(step).ToArray();
    }

    [HttpPatch("/api/user/id/{platformId}/ban")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [Authorize(Policy = "RequireModerator")]
    public IActionResult BanUser(string platformId, bool banned = true)
    {
        if (!userData.SetBannedStatus(platformId, banned)) 
            return NotFound();
        
        var user = userData.GetFullUserProfileByPlatformId(platformId);
            
        auditLog.Log($"***{User.Claims.First(i => i.Type == "username").Value}*** {(banned ? "" : "un")}banned user ***{user?.Username} ({user?.PlatformId})***");
        return Ok();

    }

    [HttpPatch("/api/user/id/{platformId}/flairs")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [Authorize(Policy = "RequireAdmin")]
    public IActionResult SetFlairs(string platformId, string? flairGuids)
    {
        var flairs = flairGuids?.Split(',');

        if (!userData.SetFlairs(platformId, flairs, out var assignedFlairs)) 
            return NotFound();
        
        var user = userData.GetFullUserProfileByPlatformId(platformId);
        
        if (assignedFlairs?.Length == 0)
            auditLog.Log($"***{User.Claims.First(i => i.Type == "username").Value}*** stripped ***{user?.Username} ({user?.PlatformId})*** of all flairs");
        else
            auditLog.Log($"***{User.Claims.First(i => i.Type == "username").Value}*** has assigned flairs ***{string.Join(", ", user?.Flairs.Select(i => i.Name)!)}*** to ***{user?.Username} ({user?.PlatformId})***");
            
        return Ok();

    }

    [HttpGet("/api/user/id/{platformId}/avatar")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetUserAvatar(string platformId)
    {
        var url = userData.GetUserProfilePictureUrl(platformId);

        if (url == null)
            return NotFound();

        var response = await HttpClient.GetAsync(new Uri(url, UriKind.Absolute));

        if (!response.IsSuccessStatusCode)
            return StatusCode(503);

        var data = await response.Content.ReadAsStreamAsync();

        using var image = SKBitmap.Decode(data);
        
        using var targetBitmap = new SKBitmap(new SKImageInfo(image.Width, image.Height, SKImageInfo.PlatformColorType, SKAlphaType.Opaque));

        using var final = SKImage.FromBitmap(image);
        
        return File(final.Encode(SKEncodedImageFormat.Jpeg, 80).ToArray(), "image/jpeg");
    }
}