namespace Arty.Api.Services;

public interface ITenantDatabaseProvisioningOperations
{
    Task ProvisionAsync(
        string serverHost,
        string databaseName,
        CancellationToken cancellationToken = default);
}
