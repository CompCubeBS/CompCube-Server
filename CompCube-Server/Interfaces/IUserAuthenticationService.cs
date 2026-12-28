namespace CompCube_Server.Interfaces;

public interface IUserAuthenticationService
{
    public Task<bool> AuthenticateUser(AuthenticationContext context);
}

public class AuthenticationContext(byte[] ticket, ulong userId, AuthenticationContext.AuthenticationProvider provider, CancellationToken token)
{
    public byte[] Ticket { get; } = ticket;
    public ulong UserId { get; } = userId;
    public AuthenticationProvider AuthProvider { get; } = provider;
    public CancellationToken CancellationToken { get; } = token;

    public enum AuthenticationProvider
    {
        Steam,
        Oculus
    }
}