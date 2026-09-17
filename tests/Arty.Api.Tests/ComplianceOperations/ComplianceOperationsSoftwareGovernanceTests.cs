using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsSoftwareGovernanceTests
{
    [Fact]
    public async Task
        Product_authorization_records_actor_history_and_rotates_concurrency()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target);

        var originalToken =
            product.ConcurrencyToken;

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    actor,
                    P.Software.AuthorizeProduct));

        var result =
            await service.SetProductGovernanceAsync(
                db,
                new SetComplianceSoftwareProductGovernanceCommand(
                    target,
                    product.Id,
                    originalToken,
                    "authorized",
                    "Approved enterprise software."));

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceStatuses
                .Authorized,
            result.GovernanceStatus);

        Assert.Equal(
            2,
            result.Version);

        Assert.NotEqual(
            originalToken,
            result.ConcurrencyToken);

        var history =
            Assert.Single(
                await db
                    .Set<ComplianceSoftwareGovernanceHistory>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceLevels
                .Product,
            history.GovernanceLevel);

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceStatuses
                .ReviewRequired,
            history.PreviousGovernanceStatus);

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceStatuses
                .Authorized,
            history.GovernanceStatus);

        Assert.Equal(
            actor,
            history.ChangedByUserId);

        Assert.Equal(
            target,
            history.ActorOrganizationId);
    }

    [Fact]
    public async Task
        Product_exception_requires_reason()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.Software.AuthorizeProduct));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetProductGovernanceAsync(
                            db,
                            new SetComplianceSoftwareProductGovernanceCommand(
                                target,
                                product.Id,
                                product.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Exception,
                                null)));

        Assert.Equal(
            "software.governance.reason-required",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        Product_exception_is_blocked_when_settings_disable_exceptions()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target);

        await SeedSoftwareRulesAsync(
            db,
            target,
            actor,
            versionLevelApprovalEnabled:
                false,
            allowExceptions:
                false);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    actor,
                    P.Software.AuthorizeProduct));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetProductGovernanceAsync(
                            db,
                            new SetComplianceSoftwareProductGovernanceCommand(
                                target,
                                product.Id,
                                product.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Exception,
                                "Temporary exception.")));

        Assert.Equal(
            "software.exception.disabled",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        Product_unauthorized_requires_reason()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.Software.MarkUnauthorized));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetProductGovernanceAsync(
                            db,
                            new SetComplianceSoftwareProductGovernanceCommand(
                                target,
                                product.Id,
                                product.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Unauthorized,
                                null)));

        Assert.Equal(
            "software.governance.reason-required",
            exception.Code);
    }

    [Fact]
    public async Task
        Product_unauthorized_requires_full_finding_permission_dependency_ceiling()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target);

        var definition =
            ComplianceOperationsPermissionCatalog.Find(
                P.Software.MarkUnauthorized)!;

        var incompletePermissions =
            definition.RequiredPermissions
                .Where(
                    permission =>
                        !string.Equals(
                            permission,
                            ArtyPermissions.Finding.Create,
                            StringComparison.Ordinal))
                .ToHashSet(
                    StringComparer.Ordinal);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                Security(
                    target,
                    target,
                    Guid.NewGuid(),
                    AccessPath.DirectMember,
                    accessGrantId:
                        null,
                    incompletePermissions));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetProductGovernanceAsync(
                            db,
                            new SetComplianceSoftwareProductGovernanceCommand(
                                target,
                                product.Id,
                                product.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Unauthorized,
                                "Not approved.")));

        Assert.Equal(
            "software.security.permission-denied",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        Product_rejects_stale_concurrency_token()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.Software.AuthorizeProduct));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetProductGovernanceAsync(
                            db,
                            new SetComplianceSoftwareProductGovernanceCommand(
                                target,
                                product.Id,
                                Guid.NewGuid(),
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Authorized,
                                null)));

        Assert.Equal(
            "software.product.concurrency.stale",
            exception.Code);
    }

    [Fact]
    public async Task
        Version_authorization_is_blocked_when_version_governance_is_disabled()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedVersionAsync(
                db,
                target);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.Software.AuthorizeVersion));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetVersionGovernanceAsync(
                            db,
                            new SetComplianceSoftwareVersionGovernanceCommand(
                                target,
                                seeded.Version.Id,
                                seeded.Version.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Authorized,
                                null)));

        Assert.Equal(
            "software.version-approval.disabled",
            exception.Code);
    }

    [Fact]
    public async Task
        Version_authorization_records_version_scoped_history_when_enabled()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var seeded =
            await SeedVersionAsync(
                db,
                target);

        await SeedSoftwareRulesAsync(
            db,
            target,
            actor,
            versionLevelApprovalEnabled:
                true,
            allowExceptions:
                true);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    actor,
                    P.Software.AuthorizeVersion));

        var result =
            await service.SetVersionGovernanceAsync(
                db,
                new SetComplianceSoftwareVersionGovernanceCommand(
                    target,
                    seeded.Version.Id,
                    seeded.Version.ConcurrencyToken,
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,
                    "Approved version."));

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceLevels
                .Version,
            result.GovernanceLevel);

        Assert.Equal(
            seeded.Version.Id,
            result.SoftwareVersionId);

        var history =
            Assert.Single(
                await db
                    .Set<ComplianceSoftwareGovernanceHistory>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            seeded.Product.Id,
            history.ComplianceSoftwareProductId);

        Assert.Equal(
            seeded.Version.Id,
            history.ComplianceSoftwareVersionId);

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceLevels
                .Version,
            history.GovernanceLevel);
    }

    [Fact]
    public async Task
        Version_exception_respects_exception_setting()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var seeded =
            await SeedVersionAsync(
                db,
                target);

        await SeedSoftwareRulesAsync(
            db,
            target,
            actor,
            versionLevelApprovalEnabled:
                true,
            allowExceptions:
                false);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    actor,
                    P.Software.AuthorizeVersion));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetVersionGovernanceAsync(
                            db,
                            new SetComplianceSoftwareVersionGovernanceCommand(
                                target,
                                seeded.Version.Id,
                                seeded.Version.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Exception,
                                "Requested exception.")));

        Assert.Equal(
            "software.exception.disabled",
            exception.Code);
    }

    [Fact]
    public async Task
        Version_unauthorized_requires_version_level_governance_enabled()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedVersionAsync(
                db,
                target);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.Software.MarkUnauthorized));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetVersionGovernanceAsync(
                            db,
                            new SetComplianceSoftwareVersionGovernanceCommand(
                                target,
                                seeded.Version.Id,
                                seeded.Version.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Unauthorized,
                                "This version is prohibited.")));

        Assert.Equal(
            "software.version-approval.disabled",
            exception.Code);
    }

    [Fact]
    public async Task
        Target_mismatch_fails_closed()
    {
        await using var db =
            CreateDb();

        var actualTarget =
            Guid.NewGuid();

        var attemptedTarget =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                actualTarget);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    actualTarget,
                    Guid.NewGuid(),
                    P.Software.AuthorizeProduct));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetProductGovernanceAsync(
                            db,
                            new SetComplianceSoftwareProductGovernanceCommand(
                                attemptedTarget,
                                product.Id,
                                product.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Authorized,
                                null)));

        Assert.Equal(
            "software.security.target-denied",
            exception.Code);
    }

    [Fact]
    public async Task
        Delegated_provider_history_preserves_actor_and_grant_provenance()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var provider =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var grant =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                SecurityForPermission(
                    target,
                    provider,
                    actor,
                    AccessPath.ProviderDelegated,
                    grant,
                    P.Software.AuthorizeProduct));

        _ =
            await service.SetProductGovernanceAsync(
                db,
                new SetComplianceSoftwareProductGovernanceCommand(
                    target,
                    product.Id,
                    product.ConcurrencyToken,
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,
                    "Provider-approved software."));

        var history =
            Assert.Single(
                await db
                    .Set<ComplianceSoftwareGovernanceHistory>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            actor,
            history.ChangedByUserId);

        Assert.Equal(
            provider,
            history.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated
                .ToString(),
            history.AccessPath);

        Assert.Equal(
            grant,
            history.AccessGrantId);
    }

    [Fact]
    public async Task
        Repeating_identical_decision_is_noop_without_new_history_or_token()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.Software.AuthorizeProduct));

        var first =
            await service.SetProductGovernanceAsync(
                db,
                new SetComplianceSoftwareProductGovernanceCommand(
                    target,
                    product.Id,
                    product.ConcurrencyToken,
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,
                    "Approved."));

        var second =
            await service.SetProductGovernanceAsync(
                db,
                new SetComplianceSoftwareProductGovernanceCommand(
                    target,
                    product.Id,
                    first.ConcurrencyToken,
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,
                    "Approved."));

        Assert.Equal(
            first.ConcurrencyToken,
            second.ConcurrencyToken);

        Assert.Equal(
            first.Version,
            second.Version);

        Assert.Single(
            await db
                .Set<ComplianceSoftwareGovernanceHistory>()
                .AsNoTracking()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Deleted_product_rejects_governance_mutation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            await SeedProductAsync(
                db,
                target,
                isDeleted:
                    true);

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.Software.AuthorizeProduct));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsSoftwareGovernanceException>(
                    () =>
                        service.SetProductGovernanceAsync(
                            db,
                            new SetComplianceSoftwareProductGovernanceCommand(
                                target,
                                product.Id,
                                product.ConcurrencyToken,
                                ComplianceOperationsSoftwareGovernanceStatuses
                                    .Authorized,
                                null)));

        Assert.Equal(
            "software.product.deleted",
            exception.Code);
    }

    [Fact]
    public async Task
        Product_governance_does_not_manufacture_version_level_decisions()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedVersionAsync(
                db,
                target);

        var originalVersionToken =
            seeded.Version.ConcurrencyToken;

        var service =
            new ComplianceOperationsSoftwareGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.Software.AuthorizeProduct));

        _ =
            await service.SetProductGovernanceAsync(
                db,
                new SetComplianceSoftwareProductGovernanceCommand(
                    target,
                    seeded.Product.Id,
                    seeded.Product.ConcurrencyToken,
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,
                    "Product approved."));

        db.ChangeTracker.Clear();

        var version =
            await db
                .Set<ComplianceSoftwareVersion>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            seeded.Version.Id);

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceStatuses
                .ReviewRequired,
            version.GovernanceStatus);

        Assert.Equal(
            originalVersionToken,
            version.ConcurrencyToken);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "software-governance-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static async Task<ComplianceSoftwareProduct>
        SeedProductAsync(
            TenantDbContext db,
            Guid target,
            bool isDeleted = false)
    {
        var product =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    target,

                NormalizedKey =
                    "contoso|agent",

                DisplayName =
                    "Contoso Agent",

                Publisher =
                    "Contoso",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,

                GovernanceReason =
                    null,

                IsDeleted =
                    isDeleted,

                AggregateFingerprint =
                    new string(
                        'a',
                        64),

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ComplianceSoftwareProduct>()
            .Add(
                product);

        await db.SaveChangesAsync();

        return product;
    }

    private static async Task<SeededVersion>
        SeedVersionAsync(
            TenantDbContext db,
            Guid target)
    {
        var product =
            await SeedProductAsync(
                db,
                target);

        var version =
            new ComplianceSoftwareVersion
            {
                TargetOrganizationId =
                    target,

                ComplianceSoftwareProductId =
                    product.Id,

                NormalizedVersion =
                    "1.0.0",

                DisplayVersion =
                    "1.0.0",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,

                GovernanceReason =
                    null,

                AggregateFingerprint =
                    new string(
                        'b',
                        64),

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ComplianceSoftwareVersion>()
            .Add(
                version);

        await db.SaveChangesAsync();

        return new(
            product,
            version);
    }

    private static async Task SeedSoftwareRulesAsync(
        TenantDbContext db,
        Guid target,
        Guid actor,
        bool versionLevelApprovalEnabled,
        bool allowExceptions)
    {
        var configuration =
            new ComplianceSoftwareRulesConfiguration
            {
                ReviewNewProducts =
                    true,

                VersionLevelApprovalEnabled =
                    versionLevelApprovalEnabled,

                AllowExceptions =
                    allowExceptions
            };

        db.Set<ComplianceOperationsSettingsSection>()
            .Add(
                new ComplianceOperationsSettingsSection
                {
                    TargetOrganizationId =
                        target,

                    SectionKey =
                        ComplianceOperationsSettingsSectionKeys
                            .SoftwareRules,

                    SchemaVersion =
                        1,

                    ConfigurationJson =
                        JsonSerializer.Serialize(
                            configuration,
                            ComplianceOperationsSettingsDefaults
                                .JsonOptions),

                    Version =
                        1,

                    CreatedByUserId =
                        actor,

                    UpdatedByUserId =
                        actor,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });

        await db.SaveChangesAsync();
    }

    private static ICurrentSecurityContext
        DirectSecurity(
            Guid target,
            Guid user,
            string permission) =>
        SecurityForPermission(
            target,
            target,
            user,
            AccessPath.DirectMember,
            accessGrantId:
                null,
            permission);

    private static ICurrentSecurityContext
        SecurityForPermission(
            Guid target,
            Guid actorOrganizationId,
            Guid user,
            AccessPath accessPath,
            Guid? accessGrantId,
            string permission)
    {
        var definition =
            ComplianceOperationsPermissionCatalog.Find(
                permission)
            ??
            throw new InvalidOperationException(
                $"Permission '{permission}' is not defined.");

        return Security(
            target,
            actorOrganizationId,
            user,
            accessPath,
            accessGrantId,
            definition.RequiredPermissions
                .ToHashSet(
                    StringComparer.Ordinal));
    }

    private static ICurrentSecurityContext Security(
        Guid target,
        Guid actorOrganizationId,
        Guid user,
        AccessPath accessPath,
        Guid? accessGrantId,
        IReadOnlySet<string> permissions)
    {
        return new FixedSecurityContext(
            new ActiveSecurityContext(
                user,
                target,
                actorOrganizationId,
                null,
                accessPath,
                null,
                accessGrantId,
                permissions));
    }

    private sealed class FixedSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public FixedSecurityContext(
            ActiveSecurityContext current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }

    private sealed record SeededVersion(
        ComplianceSoftwareProduct Product,
        ComplianceSoftwareVersion Version);
}