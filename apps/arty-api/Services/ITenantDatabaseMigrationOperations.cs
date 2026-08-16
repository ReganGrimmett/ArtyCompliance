namespace Arty.Api.Services;

public interface ITenantDatabaseMigrationOperations
{
    Task MigrateAsync(
        Guid organizationId,
        string serverHost,
        string databaseName,
        CancellationToken cancellationToken = default);
}