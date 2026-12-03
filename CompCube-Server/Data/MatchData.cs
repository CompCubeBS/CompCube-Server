using CompCube_Models.Models.ClientData;
using CompCube_Server.Data.Schema;
using CompCube_Server.Gameplay.Match.MatchDataStorage;

namespace CompCube_Server.Data;

public class MatchData(IServiceScopeFactory serviceScopeFactory)
{
    public MatchProgressionDataHelper CreateInitialMatchData(UserProfile red, UserProfile blue)
    {
        using var scope = serviceScopeFactory.CreateScope();
        using var context = scope.ServiceProvider.GetService<DataContext>()!;
        
        var redUserModel = context.Users.Single(i => i.PlatformId == red.PlatformId);
        var blueUserModel = context.Users.Single(i => i.PlatformId == blue.PlatformId);

        var guid = Guid.NewGuid().ToString();

        var matchInfo = new MatchInfo
        {
            Guid = guid,
            RedPlayer = redUserModel,
            BluePlayer = blueUserModel,
        };

        context.MatchData.Add(matchInfo);

        context.SaveChanges();

        return new MatchProgressionDataHelper(this, guid);
    }
}