using CompCube_Models.Models.Map;
using CompCube_Server.Api.BeatSaver;
using CompCube_Server.Data;
using CompCube_Server.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;

namespace CompCube_Server.Api.Controllers;

[ApiController]
public class MapApiController(BeatmapPoolData beatmapPoolData, BeatSaverService beatSaver, IAuditLog auditLog) : ControllerBase
{
    [HttpGet("/api/maps/hashes")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [AllowAnonymous]
    public ActionResult<string[]> GetAllMapHashes() => beatmapPoolData.GetFullBeatmapDataFromActivePools().Select(i => i.Hash).ToArray();

    [HttpGet("/api/maps/guid/{guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [AllowAnonymous]
    public ActionResult<CCBeatmapDataFull> GetMapByGuid(string guid)
    {
        var beatmap = beatmapPoolData.GetBeatmapByGuid(guid);
        
        if (beatmap is null)
            return NotFound();

        return beatmap;
    }

    [HttpDelete("/api/maps/guid/{guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [Authorize(Policy = "RequireAdmin")]
    public ActionResult DeleteMap(string guid)
    {
        var beatmap = beatmapPoolData.GetBeatmapByGuid(guid);

        if (beatmap is null)
            return NotFound();
        
        beatmapPoolData.AssignBeatmapToEmptyPool(beatmap.Guid);
        
        return Ok();
    }

    [HttpGet("/api/maps/active")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [AllowAnonymous]
    public ActionResult<CCBeatmapDataFull[]> GetMaps()
    {
        var beatmaps = beatmapPoolData.GetFullBeatmapDataFromActivePools();

        return beatmaps.ToArray();
    }

    [HttpGet("/api/maps/pool/{pool:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [AllowAnonymous]
    public ActionResult<CCBeatmapDataFull[]> GetMapPool(int pool)
    {
        var beatmaps = beatmapPoolData.GetBeatmapsByPool(pool);

        if (beatmaps == null)
            return NotFound();
        
        return beatmaps.ToArray();
    }

    [HttpGet("/api/maps/playlist")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [AllowAnonymous]
    public ActionResult<string> GetPlaylist()
    {
        var allMaps = beatmapPoolData.GetAllMapsFromActivePools();

        var songs = new List<PlaylistSong>();

        foreach (var song in allMaps)
        {
            if (songs.Any(i => i.Hash == song.Hash))
                continue;
            
            var allSimilarHashes = allMaps.Where(i => i.Hash.Equals(song.Hash, StringComparison.CurrentCultureIgnoreCase));

            var playlistSong = new PlaylistSong(song.Hash, allSimilarHashes.Select(i => i.Difficulty).ToArray());
            
            songs.Add(playlistSong);
        }

        var jObject = new JObject
        {
            {"playlistTitle", "CompCube Maps"},
            {"playlistAuthor", "CompCube Team"},
            {"songs", new JArray(songs.Select(i => i.GetJsonObject()))}
        };

        return jObject.ToString();
    }

    [HttpPost("/api/maps/forceAddByKey")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Authorize(Policy = "RequireAdmin")]
    public async Task<IActionResult> ForceAddMapByBeatSaverKey(string key, string difficulty, string category, string poolIds)
    {
        if (!Enum.TryParse<CCBeatmapData.DifficultyType>(difficulty, out var difficultyType) || 
            !Enum.TryParse<CCBeatmapData.Category>(category, out var categoryType))
            return BadRequest();

        var beatmap = await beatSaver.GetBeatmapFromKey(key);

        var version = beatmap["versions"]![0]!;
        
        var hash = version["hash"]!.Value<string>()!;
        
        var diff = version["diffs"]!.SingleOrDefault(i => i["characteristic"]!.Value<string>() == "Standard" && i["difficulty"]!.Value<string>() == difficulty);

        if (diff is null)
            return NotFound();

        var seconds = (int) Math.Ceiling(diff["seconds"]!.Value<float>());
        
        var maxScore = diff["maxScore"]!.Value<int>();
        
        var songArtist = beatmap["metadata"]!.Value<string>("songAuthorName")!;
        var songTitle = beatmap["metadata"]!.Value<string>("songName")!;
        var coverUrl = beatmap["versions"]![0]!.Value<string>("coverURL")!;
        var mapper = beatmap["metadata"]!.Value<string>("levelAuthorName")!;
        
        var guid = beatmapPoolData.AddMap(hash, songTitle, songArtist, mapper, coverUrl, difficultyType, categoryType, maxScore, seconds, poolIds.Split(",").Select(i => int.Parse(i)).ToArray());

        auditLog.Log($"***{User.Claims.First(i => i.Type == "username").Value}*** forcefully added beatmap ***{key} ({guid})*** to pools {poolIds}");
        
        return Ok();
    }

    [HttpPatch("/api/maps/setPoolActive")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [Authorize(Policy = "RequireAdmin")]
    public IActionResult SetPoolActive(int id, bool active)
    {
        if (!beatmapPoolData.SetPoolActiveState(id, active))
            return BadRequest();
        
        auditLog.Log($"***{User.Claims.First(i => i.Type == "username")}*** set pool ***{id}*** {(active ? "active" : "inactive")}");

        return Ok();
    }

    [HttpPost("/api/maps/forceadd")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Authorize(Policy = "RequireAdmin")]
    public async Task<IActionResult> AddMap( 
        string hash, 
        string difficulty, 
        string category,
        int maxScore,
        int durationSeconds,
        string poolIds
        )
    {
        if (!Enum.TryParse<CCBeatmapData.DifficultyType>(difficulty, out var difficultyType) || 
            !Enum.TryParse<CCBeatmapData.Category>(category, out var categoryType))
            return BadRequest();
        
        var beatmap = await beatSaver.GetBeatmapFromHash(hash);
        
        if (beatmap is null)
            return NotFound();
        
        var songArtist = beatmap["metadata"]!.Value<string>("songAuthorName")!;
        var songTitle = beatmap["metadata"]!.Value<string>("songName")!;
        var coverUrl = beatmap["versions"]![0]!.Value<string>("coverURL")!;
        var mapper = beatmap["metadata"]!.Value<string>("levelAuthorName")!;

        var guid = beatmapPoolData.AddMap(hash, songTitle, songArtist, mapper, coverUrl, difficultyType, categoryType, maxScore, durationSeconds, poolIds.Split(",").Select(i => int.Parse(i)).ToArray());

        auditLog.Log($"***{User.Claims.First(i => i.Type == "username").Value}*** forcefully added beatmap ***{songTitle} ({guid})*** to pools {poolIds}");
        
        return Ok();
    }
}

public class PlaylistSong(string hash, CCBeatmapData.DifficultyType[] difficultyTypes)
{
    public readonly string Hash = hash;

    public readonly CCBeatmapData.DifficultyType[] DifficultyTypes = difficultyTypes;

    public JObject GetJsonObject()
    {
        var difficultiesObject = new JArray();

        foreach (var diff in DifficultyTypes)
        {
            difficultiesObject.Add(new JObject
            {
                {"characteristic", "Standard"},
                {"name", diff.ToString()}
            });
        }
        
        var jObject = new JObject
        {
            {"hash", Hash},
            {"difficulties", difficultiesObject}
        };

        return jObject;
    }
}