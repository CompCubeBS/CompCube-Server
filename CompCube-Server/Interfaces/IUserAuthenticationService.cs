namespace CompCube_Server.Interfaces;

public interface IUserAuthenticationService
{
    public Task<bool> AuthenticateUser(AuthenticationContext context);
}

public class AuthenticationContext(byte[] ticket, ulong userId, AuthenticationContext.AuthenticationProvider provider, string userCountry, string providedUserName, CancellationToken token)
{
    public byte[] Ticket { get; } = ticket;
    public ulong UserId { get; } = userId;
    public AuthenticationProvider AuthProvider { get; } = provider;
    public CancellationToken CancellationToken { get; } = token;
    
    public string UserName { get; } = providedUserName;
    
    public string UserCountry { get; } = userCountry;

    public enum AuthenticationProvider
    {
        Steam,
        Oculus
    }
}