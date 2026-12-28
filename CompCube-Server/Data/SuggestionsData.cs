using CompCube_Models.Models.ClientData;
using CompCube_Models.Models.Map;
using CompCube_Server.Config;
using CompCube_Server.Data.Schema;
using Microsoft.EntityFrameworkCore;

namespace CompCube_Server.Data;

public class SuggestionsData(IServiceScopeFactory scopeFactory)
{
    public bool PostSuggestion(string key, CCBeatmapData.DifficultyType difficulty,
        CCBeatmapData.Category category, UserProfileFull suggesterProfile)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;

        var suggester = context.Users.Find(suggesterProfile.Guid);

        if (suggester == null)
            return false;

        context.BeatmapSuggestions.Add(new BeatmapSuggestion()
        {
            Guid = Guid.NewGuid().ToString(),
            BeatmapKey = key,
            BeatmapDifficulty = difficulty,
            BeatmapCategory = category,
            Suggester = suggester,
            WasUsed = false,
            DateSuggested = DateTimeOffset.UtcNow
        });
        
        context.SaveChanges();
        return true;
    }
    
    public BeatmapSuggestionDTO? SetUsed(string guid)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var beatmap = context.BeatmapSuggestions.Include(p => p.Suggester).FirstOrDefault(p => p.Guid == guid);
        
        if (beatmap == null)
            return null;
        
        beatmap.WasUsed = true;
        
        context.SaveChanges();
        
        return GetDTOFromModel(beatmap, context, scope.ServiceProvider.GetService<ConfigHelper>()!);
    }
    
    public BeatmapSuggestionDTO? GetSuggestionByGuid(string guid)
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var beatmap = context.BeatmapSuggestions.Include(p => p.Suggester).FirstOrDefault(p => p.Guid == guid);

        if (beatmap == null)
            return null;
        
        return GetDTOFromModel(beatmap, context, scope.ServiceProvider.GetService<ConfigHelper>()!);
    }
    
    public BeatmapSuggestionDTO[] GetUnusedSuggestions() => GetAllSuggestions().Where(i => !i.WasUsed).ToArray();

    public BeatmapSuggestionDTO[] GetAllSuggestions()
    {
        using var scope = scopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var config = scope.ServiceProvider.GetService<ConfigHelper>()!;

        return context.BeatmapSuggestions.Include(p => p.Suggester).Select(i => GetDTOFromModel(i, context, config)).ToArray();
    }

    public static BeatmapSuggestionDTO GetDTOFromModel(BeatmapSuggestion suggestion, DataContext context,
        ConfigHelper helper) =>
        new(
            suggestion.Guid,
            UserData.GetFullUserProfileFromModel(suggestion.Suggester, context, helper),
            suggestion.BeatmapKey,
            suggestion.BeatmapDifficulty,
            suggestion.BeatmapCategory,
            suggestion.DateSuggested,
            suggestion.WasUsed
        );
}

public class BeatmapSuggestionDTO(string guid, UserProfileFull suggester, string key, CCBeatmapData.DifficultyType difficulty, CCBeatmapData.Category category, DateTimeOffset dateSuggested, bool wasUsed)
{
    public string Guid { get; } = guid;
    public UserProfileFull Suggester { get; } = suggester;
    public string Key { get; } = key;
    public CCBeatmapData.DifficultyType DifficultyType { get; } = difficulty;
    public CCBeatmapData.Category Category { get; } = category;
    public DateTimeOffset DateSuggested { get; } = dateSuggested;
    public bool WasUsed { get; } = wasUsed;
}