using System.Text;
using CompCube_Server.Data;
using CompCube_Server.Interfaces;
using Newtonsoft.Json.Linq;

namespace CompCube_Server.Services.Auth;

public class OculusUserAuthenticationService(UserData userdata, ILogger<OculusUserAuthenticationService> logger) : IUserAuthenticationService
{
    private readonly HttpClient _httpClient = new();
    
    public async Task<bool> AuthenticateUser(AuthenticationContext context)
    {
        var ticket = Encoding.UTF8.GetString(context.Ticket);

        var request = new HttpRequestMessage()
        {
            RequestUri = new Uri("https://graph.oculus.com/me"),
            Method = HttpMethod.Get,
            Headers =
            {
                { "Authorization", $"Bearer {ticket}" }
            }
        };
        
        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogInformation($"Failed to authenticate user {context.UserId}: Oculus responded with {response.StatusCode}");
            return false;
        }

        var jObj = JObject.Parse(await response.Content.ReadAsStringAsync());

        var userId = jObj["id"]?.Value<ulong>();

        if (userId == null)
            return false;
        
        userdata.Upsert(userId.Value, context.UserName, "https://cdn.scoresaber.com/avatars/oculus.png?v=1781213201", context.UserCountry);

        return true;
    }
}