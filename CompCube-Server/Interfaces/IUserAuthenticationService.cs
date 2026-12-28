namespace CompCube_Server.Interfaces;

public interface IUserAuthenticationService
{
    public bool AuthenticateUser(string token);
}