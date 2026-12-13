using CompCube_Models.Models.Map;
using CompCube_Server.Data.Schema;
using Microsoft.EntityFrameworkCore;

namespace CompCube_Server.Data;

public class BeatmapPoolData(IServiceScopeFactory scopeFactory, ILogger<BeatmapPoolData> logger)
{
    public CCBeatmapDataFull[]? GetBeatmapsByPool(int poolId)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var pool = context.Pools.Include(pool => pool.Maps).SingleOrDefault(i => i.Id == poolId);

        if (pool == null)
            return null;
        
        return pool.Maps.Select(GetBeatmapInfoFromDTO).ToArray();
    }
    
    public bool SetPoolActiveState(int id, bool active)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var pool = context.Pools.SingleOrDefault(i => i.Id == id);

        if (pool == null)
            return false;
        
        pool.Active = active;
        
        context.SaveChanges();

        return true;
    }

    public static CCBeatmapDataFull GetBeatmapInfoFromDTO(Beatmap beatmap) => 
        new CCBeatmapDataFull(beatmap.SongTitle, beatmap.SongAuthor, beatmap.MapperName, beatmap.SongCoverUrl, beatmap.Guid, beatmap.Hash, beatmap.Difficulty, beatmap.Category, beatmap.MaxScore, beatmap.DurationSeconds);

    public List<CCBeatmapData> GetAllMapsFromActivePools()
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var pools = context.Pools.Include(p => p.Maps).Where(i => i.Active);
        
        var maps = new List<CCBeatmapData>();

        foreach (var pool in pools)
        {
            maps = maps.Concat(pool.Maps.Select(i => new CCBeatmapData(i.Guid, i.Hash, i.Difficulty, i.Category, i.MaxScore, i.DurationSeconds))).ToList();
        }

        return maps;
    }

    public List<CCBeatmapDataFull> GetFullBeatmapDataFromActivePools()
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var pools = context.Pools.Include(p => p.Maps).Where(i => i.Active);
        
        var maps = new List<CCBeatmapDataFull>();

        foreach (var pool in pools)
        {
            maps = maps.Concat(pool.Maps.Select(i => new CCBeatmapDataFull(i.SongTitle, i.SongAuthor, i.MapperName, i.SongCoverUrl, i.Guid, i.Hash, i.Difficulty, i.Category, i.MaxScore, i.DurationSeconds))).ToList();
        }

        return maps;
    }

    public void AssignBeatmapToEmptyPool(string guid)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var beatmap = context.Beatmaps.Include(p => p.Pools).SingleOrDefault(i => i.Guid == guid);

        if (beatmap is null)
            return;
        
        var poolZero = context.Pools.SingleOrDefault(i => i.Id == -1);

        if (poolZero is null)
        {
            poolZero = new Pool()
            {
                Id = -1,
                Active = false,
                Maps = []
            };
            context.Pools.Add(poolZero);
            context.SaveChanges();
        }

        beatmap.Pools = [poolZero];
        
        context.SaveChanges();
    }

    public CCBeatmapDataFull? GetBeatmapByGuid(string guid)
    {
        using var scope = scopeFactory.CreateScope();

        using var dataContext = scope.ServiceProvider.GetService<DataContext>()!;
        
        var beatmap = dataContext.Beatmaps.FirstOrDefault(i => i.Guid == guid);

        if (beatmap == null)
            return null;
        
        return new CCBeatmapDataFull(beatmap.SongTitle, beatmap.SongAuthor, beatmap.MapperName, beatmap.SongCoverUrl, beatmap.Guid, beatmap.Hash, beatmap.Difficulty, beatmap.Category, beatmap.MaxScore, beatmap.DurationSeconds);
    }
    
    public CCBeatmapDataFull[] GetQualifiedMaps()
    {
        using var scope = scopeFactory.CreateScope();

        using var dataContext = scope.ServiceProvider.GetService<DataContext>()!;
        
        return dataContext.Beatmaps
            .Include(i => i.Pools)
            .Where(i => i.Pools.Count == 0)
            .Select(i => new CCBeatmapDataFull(i.SongTitle, i.SongAuthor, i.MapperName, i.SongCoverUrl, i.Guid, i.Hash, i.Difficulty, i.Category, i.MaxScore, i.DurationSeconds))
            .ToArray();
    }
    
    public void AssignPoolToMap(string guid, int poolNum)
    {
        using var scope = scopeFactory.CreateScope();

        var context = scope.ServiceProvider.GetService<DataContext>()!;

        try
        {
            var map = context.Beatmaps
                .Include(p => p.Pools)
                .FirstOrDefault(i => i.Guid == guid);

            if (map == null)
                return;

            var pool = context.Pools.FirstOrDefault(i => i.Id == poolNum);

            if (pool == null)
                return;

            map.Pools.RemoveAll(i => i.Id == -1);
            pool.Maps.Add(map);
            
            context.SaveChanges();
        }
        catch (Exception e)
        {
            logger.LogError(e, $"Failed to assign map {guid} to pool {poolNum}");
            throw;
        }
    }
    
    public List<CCBeatmapData> GetMaps()
    {
        using var scope = scopeFactory.CreateScope();
        
        var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        return context.Beatmaps
            .Include(i => i.Pools)
            .Where(i => i.Pools.Count == 0)
            .ToArray()
            .Select(i => new CCBeatmapData(i.Guid, i.Hash, i.Difficulty, i.Category, i.MaxScore, i.DurationSeconds))
            .ToList();
    }
    
    public string AddMap(string hash, 
        string songTitle,
        string songArtist,
        string mapperName,
        string coverUrl,
        CCBeatmapData.DifficultyType difficulty,
        CCBeatmapData.Category category,
        int maxScore,
        int durationSeconds,
        int[]? poolIds = null)
    {
        using var scope = scopeFactory.CreateScope();
        
        var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        poolIds ??= [];

        try
        {
            foreach (var poolId in poolIds)
            {
                if (context.Pools.Any(i => i.Id == poolId))
                    continue;

                context.Pools.Add(new Pool()
                {
                    Id = poolId,
                    Maps = []
                });
            }
            
            var pools = poolIds
                .Select(i => context.Pools.FirstOrDefault(j => j.Id == i))
                .Where(i => i != null);

            var guid = Guid.NewGuid().ToString();
            
            context.Beatmaps.Add(new Beatmap()
            {
                Guid = guid,
                Hash = hash,
                Difficulty = difficulty,
                Category = category,
                MaxScore = maxScore,
                DurationSeconds = durationSeconds,
                Pools = pools.ToList()!,
                SongTitle = songTitle,
                SongAuthor = songArtist,
                SongCoverUrl = coverUrl,
                MapperName = mapperName
            });

            context.SaveChanges();

            return guid;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, $"Failed to add beatmap {hash}");
            throw;
        }
    }
}