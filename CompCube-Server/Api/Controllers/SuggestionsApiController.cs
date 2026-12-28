using CompCube_Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CompCube_Server.Api.Controllers;

[ApiController]
public class SuggestionsApiController(SuggestionsData suggestions) : ControllerBase
{
    [HttpGet("/api/suggestions/unused")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [Authorize(Policy = "RequirePooler")]
    public ActionResult<BeatmapSuggestionDTO[]> GetUnusedSuggestions() => suggestions.GetUnusedSuggestions();
    
    [HttpGet("/api/suggestions")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [Authorize(Policy = "RequirePooler")]
    public ActionResult<BeatmapSuggestionDTO[]> GetAllSuggestions() => suggestions.GetAllSuggestions();
    
    [HttpGet("/api/suggestions/{guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Authorize(Policy = "RequirePooler")]
    public ActionResult<BeatmapSuggestionDTO> GetSuggestionByGuid(string guid)
    {
        var suggestion = suggestions.GetSuggestionByGuid(guid);

        if (suggestion == null)
            return NotFound();
        
        return suggestion;
    }

    [HttpPatch("/api/suggestions/{guid}/markUsed")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Authorize(Policy = "RequirePooler")]
    public ActionResult<BeatmapSuggestionDTO> MarkUsedSuggestionByGuid(string guid)
    {
        var suggestion = suggestions.SetUsed(guid);
        
        if (suggestion == null)
            return NotFound();
        
        return suggestion;
    }
}