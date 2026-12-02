using CompCube_Models.Models.ClientData;
using CompCube_Models.Models.Map;

namespace CompCube_Server.Interfaces;

public interface IAuditLog
{
    public void Log(string text);
}