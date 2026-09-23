using Arty.Api.Data;
using Arty.Api.Data.Tenant.Frameworks;
using Arty.Application.ProviderOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services;

public sealed class CanonicalOrganizationDataMigrationService
{
    private readonly ArtyDbContext
        _controlPlane;

    private readonly TenantDbContextResolver
        _tenantResolver;

    public CanonicalOrganizationDataMigrationService(
        ArtyDbContext controlPlane,
        TenantDbContextResolver tenantResolver)
    {
        _controlPlane =
            controlPlane ??
            throw new ArgumentNullException(
                nameof(controlPlane));

        _tenantResolver =
            tenantResolver ??
            throw new ArgumentNullException(
                nameof(tenantResolver));
    }

    public async Task<int> MigrateAllAsync(
        CancellationToken cancellationToken = default)
    {
        /*
         * STEP240OBR31R8B_CANONICAL_TENANT_MIGRATION_AUTHORITY
         *
         * Runtime tenant access no longer derives physical authority
         * from the legacy TenantDatabases registry. Migration must use
         * the same canonical OrganizationAuthorityState ->
         * OrganizationDataInstance boundary as runtime access.
         *
         * CreateForTrustedMaintenanceAsync resolves existing authority
         * only and therefore cannot bootstrap legacy authority as a
         * migration side effect.
         */
        var authorities =
            await _controlPlane
                .OrganizationAuthorityStates
                .AsNoTracking()
                .Join(
                    _controlPlane
                        .Organizations
                        .AsNoTracking(),
                    authority =>
                        authority.OrganizationId,
                    organization =>
                        organization.Id,
                    (
                        authority,
                        organization
                    ) =>
                        new
                        {
                            authority.OrganizationId,
                            authority.Status,
                            authority.PendingTransitionId,
                            authority.AuthorityEpoch,
                            organization.IsActive
                        })
                .Where(
                    value =>
                        value.IsActive)
                .OrderBy(
                    value =>
                        value.OrganizationId)
                .ToArrayAsync(
                    cancellationToken);

        var migratedCount =
            0;

        var failures =
            new List<InvalidOperationException>();

        foreach (var authority in authorities)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            try
            {
                /*
                 * Fail closed instead of migrating an indeterminate
                 * source/target while an authority transition exists.
                 */
                if (
                    !string.Equals(
                        authority.Status,
                        OrganizationAuthorityStatuses.Stable,
                        StringComparison.Ordinal) ||
                    authority.PendingTransitionId.HasValue ||
                    authority.AuthorityEpoch <= 0)
                {
                    throw new InvalidOperationException(
                        "Organization data authority is not stable for migration.");
                }

                await using var tenantDb =
                    await _tenantResolver
                        .CreateForTrustedMaintenanceAsync(
                            authority.OrganizationId,
                            cancellationToken);

                await tenantDb.Database
                    .MigrateAsync(
                        cancellationToken);

                /*
                 * Preserve the established post-schema migration
                 * synchronization behavior from the legacy PostgreSQL
                 * migration operation.
                 */
                await BuiltInCmmcFrameworkSynchronizer
                    .SynchronizeAsync(
                        tenantDb,
                        authority.OrganizationId,
                        cancellationToken);

                await BuiltInCmmcFrameworkSynchronizationVerifier
                    .VerifyAsync(
                        tenantDb,
                        authority.OrganizationId,
                        cancellationToken);

                await Arty.Api.Data.Tenant.Artifacts
                    .BuiltInInScopeTechnologySynchronizer
                    .SynchronizeAsync(
                        tenantDb,
                        authority.OrganizationId,
                        cancellationToken);

                await Arty.Api.Data.Tenant.Artifacts
                    .CanonicalArtifactMigrationSynchronizer
                    .SynchronizeAsync(
                        tenantDb,
                        authority.OrganizationId,
                        cancellationToken);

                migratedCount++;
            }
            catch (OperationCanceledException)
                when (
                    cancellationToken
                        .IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failures.Add(
                    new InvalidOperationException(
                        $"Canonical Organization data migration failed for Organization {authority.OrganizationId}.",
                        exception));
            }
        }

        if (failures.Count == 1)
        {
            throw failures[0];
        }

        if (failures.Count > 1)
        {
            throw new AggregateException(
                $"Canonical Organization data migration completed with {migratedCount} successful migration(s) and {failures.Count} failed migration(s).",
                failures);
        }

        return migratedCount;
    }
}