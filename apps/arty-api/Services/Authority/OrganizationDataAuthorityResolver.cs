using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Entities;
using Arty.Application.ProviderOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Authority;

public sealed class
    OrganizationDataAuthorityUnavailableException
    : InvalidOperationException
{
    public OrganizationDataAuthorityUnavailableException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed record ResolvedOrganizationDataAuthority(
    Guid OrganizationId,
    Guid InstanceId,
    long AuthorityEpoch,
    string HostingModel,
    string ServerHost,
    string DatabaseName,
    string? DatabaseCredentialReference,
    string StorageBindingKey);

public sealed class OrganizationDataAuthorityResolver
{
    private readonly ArtyDbContext _db;

    public OrganizationDataAuthorityResolver(
        ArtyDbContext db)
    {
        _db = db;
    }

    public async Task<ResolvedOrganizationDataAuthority>
        ResolveAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            throw Failure(
                "authority.organization_required",
                "Target Organization is required.");
        }

        var state =
            await _db.OrganizationAuthorityStates
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId,
                    cancellationToken);

        if (state is null)
        {
            state =
                await BootstrapLegacyAuthorityAsync(
                    organizationId,
                    cancellationToken);
        }

        return await ResolveStableAsync(
            state,
            cancellationToken);
    }

    /*
     * STEP238IGCA_NON_BOOTSTRAPPING_MAINTENANCE_AUTHORITY
     *
     * Trusted maintenance inspection/staging must never create or
     * bootstrap Organization authority as an incidental side effect.
     * Missing or unstable authority fails closed.
     */
    internal async Task<ResolvedOrganizationDataAuthority>
        ResolveExistingAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            throw Failure(
                "authority.organization_required",
                "Target Organization is required.");
        }

        var state =
            await _db.OrganizationAuthorityStates
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId,
                    cancellationToken);

        if (state is null)
        {
            throw Failure(
                "authority.state_missing",
                "Organization data authority is not established. Trusted maintenance will not bootstrap legacy authority.");
        }

        return await ResolveStableAsync(
            state,
            cancellationToken);
    }

    private async Task<OrganizationAuthorityState>
        BootstrapLegacyAuthorityAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var existingInstanceCount =
            await _db.OrganizationDataInstances
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId,
                    cancellationToken);

        if (existingInstanceCount != 0)
        {
            throw Failure(
                "authority.state_missing",
                "Organization has registered data instances but no canonical authority state.");
        }

        var tenantDatabase =
            await _db.TenantDatabases
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId,
                    cancellationToken);

        if (tenantDatabase is null)
        {
            throw Failure(
                "authority.legacy_registration_missing",
                "No canonical Organization data instance is registered.");
        }

        if (
            !string.Equals(
                tenantDatabase.ProvisioningStatus,
                TenantProvisioningStatuses.Provisioned,
                StringComparison.OrdinalIgnoreCase) ||
            !TenantDatabaseConventions
                .IsExpectedDatabaseName(
                    organizationId,
                    tenantDatabase.DatabaseName) ||
            string.IsNullOrWhiteSpace(
                tenantDatabase.ServerHost))
        {
            throw Failure(
                "authority.legacy_registration_invalid",
                "Legacy tenant database registration failed authority bootstrap validation.");
        }

        var now =
            DateTime.UtcNow;

        var instance =
            new OrganizationDataInstance
            {
                Id =
                    tenantDatabase.Id,

                OrganizationId =
                    organizationId,

                RegistrationIdempotencyKey =
                    tenantDatabase.Id,

                LegacyTenantDatabaseId =
                    tenantDatabase.Id,

                HostingModel =
                    OrganizationDataHostingModels.Hosted,

                Purpose =
                    OrganizationDataInstancePurposes.Working,

                LifecycleState =
                    OrganizationDataInstanceLifecycleStates.Ready,

                ServerHost =
                    tenantDatabase.ServerHost.Trim(),

                DatabaseName =
                    tenantDatabase.DatabaseName.Trim(),

                StorageBindingKey =
                    "default",

                RegisteredAccessPath =
                    "LegacyBootstrap",

                CreatedAtUtc =
                    tenantDatabase.CreatedAtUtc,

                UpdatedAtUtc =
                    now
            };

        var state =
            new OrganizationAuthorityState
            {
                OrganizationId =
                    organizationId,

                CurrentInstanceId =
                    instance.Id,

                AuthorityEpoch =
                    1,

                Status =
                    OrganizationAuthorityStatuses.Stable,

                EstablishedAtUtc =
                    now,

                UpdatedAtUtc =
                    now
            };

        _db.OrganizationDataInstances.Add(
            instance);

        _db.OrganizationAuthorityStates.Add(
            state);

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);

            return state;
        }
        catch (DbUpdateException)
        {
            /*
             * Another concurrent request may have completed
             * the deterministic legacy bootstrap first.
             * Clear only local uncommitted tracking and reload
             * the canonical state.
             */
            _db.ChangeTracker.Clear();

            return await _db
                .OrganizationAuthorityStates
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.OrganizationId ==
                            organizationId,
                    cancellationToken)
                ?? throw Failure(
                    "authority.bootstrap_conflict",
                    "Organization authority bootstrap could not be resolved uniquely.");
        }
    }

    private async Task<ResolvedOrganizationDataAuthority>
        ResolveStableAsync(
            OrganizationAuthorityState state,
            CancellationToken cancellationToken)
    {
        if (
            !string.Equals(
                state.Status,
                OrganizationAuthorityStatuses.Stable,
                StringComparison.Ordinal) ||
            state.PendingTransitionId.HasValue ||
            state.AuthorityEpoch <= 0)
        {
            throw Failure(
                "authority.not_stable",
                "Organization data authority is not stable. Tenant access fails closed until authority is resolved.");
        }

        var instance =
            await _db.OrganizationDataInstances
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            state.CurrentInstanceId &&
                        value.OrganizationId ==
                            state.OrganizationId,
                    cancellationToken);

        if (
            instance is null ||
            !string.Equals(
                instance.Purpose,
                OrganizationDataInstancePurposes.Working,
                StringComparison.Ordinal) ||
            !string.Equals(
                instance.LifecycleState,
                OrganizationDataInstanceLifecycleStates.Ready,
                StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(
                instance.ServerHost) ||
            string.IsNullOrWhiteSpace(
                instance.DatabaseName) ||
            string.IsNullOrWhiteSpace(
                instance.StorageBindingKey))
        {
            throw Failure(
                "authority.current_instance_invalid",
                "Canonical Organization authority points to an invalid working data instance.");
        }

        return new ResolvedOrganizationDataAuthority(
            state.OrganizationId,
            instance.Id,
            state.AuthorityEpoch,
            instance.HostingModel,
            instance.ServerHost,
            instance.DatabaseName,
            instance.DatabaseCredentialReference,
            instance.StorageBindingKey);
    }

    private static
        OrganizationDataAuthorityUnavailableException
        Failure(
            string code,
            string message)
    {
        return new OrganizationDataAuthorityUnavailableException(
            code,
            message);
    }
}