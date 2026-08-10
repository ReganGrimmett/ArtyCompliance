namespace Arty.Api.Services.Authentication;

public interface IEntraTenantValidator
{
    Task<bool> IsAllowedAsync(
        string tenantId,
        string issuer,
        CancellationToken cancellationToken = default);
}
