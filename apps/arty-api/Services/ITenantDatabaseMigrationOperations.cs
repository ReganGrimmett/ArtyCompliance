namespace Arty.Api.Services;

public interface ITenantDatabaseMigrationOperations
{
    Task MigrateAsync(
        string serverHost,
        string databaseName,
        CancellationToken cancellationToken = default);
}
