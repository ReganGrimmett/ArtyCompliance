namespace Arty.Api.Services;

public interface ITenantDatabaseProvisioningOperations
{
    Task ProvisionAsync(
        Guid organizationId,
        string serverHost,
        string databaseName,
        CancellationToken cancellationToken = default);
}