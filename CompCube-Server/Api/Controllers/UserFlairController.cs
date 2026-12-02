using CompCube_Models.Models.ClientData;
using CompCube_Server.Data;
using CompCube_Server.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompCube_Server.Api.Controllers;

[ApiController]
[Authorize(Policy = "RequireAdmin")]
public class UserFlairController(UserFlairData flairData, IAuditLog auditLog) : ControllerBase
{
    [HttpGet("/api/flairs")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<Flair[]> GetFlairs() => flairData.GetAllFlairs();

    [HttpPost("/api/flair/create")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult AddFlair(string name, string color, string permissions)
    {
        var flair = flairData.CreateFlair(name, color, permissions.Split(','));
        
        auditLog.Log($"***{User.Claims.First(i => i.Type == "username").Value}*** created flair ***{flair.Name} ({flair.Guid})***");
        
        return Ok(flair);
    }

    [HttpPatch("/api/flair/update")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult UpdateFlair(string guid, string? name = null, string? color = null, string? permissions = null)
    {
        if (name == null && color == null && permissions == null)
            return BadRequest();
        
        if (flairData.UpdateFlair(guid, name, color, permissions?.Split(',')))
        {
            var flair = flairData.GetAllFlairs().Single(i => i.Guid == guid);

            var logString = $"***{User.Claims.First(i => i.Type == "username").Value}*** updated flair ***{flair.Name}***:";
            
            if (name != null)
                logString += $"\n   With name: {name}";
            if (color != null)
                logString += $"\n   With color: {color}";
            if (permissions != null)
                logString += $"\n   With permissions: {permissions}";
            
            auditLog.Log(logString);
            
            return Ok();
        }
        
        return NotFound();
    }
    

    [HttpDelete("/api/flair/delete")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DeleteFlair(string guid)
    {
        if (flairData.DeleteFlair(guid))
        {
            var flair = flairData.GetAllFlairs().Single(i => i.Guid == guid);
            
            auditLog.Log($"***{User.Claims.First(i => i.Type == "username").Value}*** deleted flair ***{flair.Name}***");
            return Ok();
        }

        return NotFound();
    }
}