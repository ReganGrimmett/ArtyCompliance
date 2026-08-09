namespace Arty.Application.Security;

public interface ICurrentSecurityContext
{
    Task<ActiveSecurityContext?> GetCurrentAsync(
        CancellationToken cancellationToken = default);
}
