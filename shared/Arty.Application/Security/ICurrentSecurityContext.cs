namespace Arty.Application.Security;

public interface ICurrentSecurityContext
{
    ActiveSecurityContext? Current { get; }
}
