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

public sealed class
    ComplianceOperationsServiceAccountGovernanceTests
{
    [Fact]
    public async Task Confirm_sets_subtype_actor_and_immutable_history()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Likely);

        var originalToken =
            seeded.Profile.ConcurrencyToken;

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    actor,
                    P.ServiceAccounts.Confirm));

        var result =
            await service.ConfirmAsync(
                db,
                new ConfirmComplianceServiceAccountCommand(
                    target,
                    seeded.Profile.Id,
                    originalToken,
                    "automation",
                    "Validated technical account."));

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed,
            result.DetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountSubtypes
                .Automation,
            result.Subtype);

        Assert.Equal(
            actor,
            result.ConfirmedByUserId);

        Assert.NotNull(
            result.ConfirmedAtUtc);

        Assert.Null(
            result.NotServiceAccountAtUtc);

        Assert.NotEqual(
            originalToken,
            result.ConcurrencyToken);

        var history =
            Assert.Single(
                await db
                    .Set<
                        ComplianceServiceAccountClassificationHistory>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Likely,
            history.PreviousDetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed,
            history.DetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountSubtypes
                .Automation,
            history.Subtype);

        Assert.Equal(
            actor,
            history.ChangedByUserId);

        Assert.Equal(
            target,
            history.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            history.AccessPath);

        Assert.Equal(
            "Validated technical account.",
            history.Reason);
    }

    [Fact]
    public async Task Not_service_account_requires_reason_and_clears_confirmation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed,
                ComplianceOperationsServiceAccountSubtypes
                    .Integration);

        seeded.Profile.ConfirmedAtUtc =
            DateTime.UtcNow.AddDays(-1);

        seeded.Profile.ConfirmedByUserId =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    actor,
                    P.ServiceAccounts.Exclude));

        var result =
            await service.MarkNotServiceAccountAsync(
                db,
                new
                    MarkComplianceServiceAccountNotServiceAccountCommand(
                        target,
                        seeded.Profile.Id,
                        seeded.Profile.ConcurrencyToken,
                        "Reviewed with the application owner; this is a human account."));

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .NotServiceAccount,
            result.DetectionStatus);

        Assert.Null(
            result.Subtype);

        Assert.Null(
            result.ConfirmedAtUtc);

        Assert.Null(
            result.ConfirmedByUserId);

        Assert.NotNull(
            result.NotServiceAccountAtUtc);

        Assert.Equal(
            actor,
            result.NotServiceAccountByUserId);

        var history =
            Assert.Single(
                await db
                    .Set<
                        ComplianceServiceAccountClassificationHistory>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed,
            history.PreviousDetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountSubtypes
                .Integration,
            history.PreviousSubtype);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .NotServiceAccount,
            history.DetectionStatus);

        Assert.Null(
            history.Subtype);
    }

    [Fact]
    public async Task Confirm_rejects_stale_concurrency_token()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Likely);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.ServiceAccounts.Confirm));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountGovernanceException>(
                    () =>
                        service.ConfirmAsync(
                            db,
                            new ConfirmComplianceServiceAccountCommand(
                                target,
                                seeded.Profile.Id,
                                Guid.NewGuid(),
                                ComplianceOperationsServiceAccountSubtypes
                                    .Automation,
                                null)));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "service-account.concurrency.stale",
            exception.Code);
    }

    [Fact]
    public async Task Confirm_rejects_unsupported_subtype()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Likely);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.ServiceAccounts.Confirm));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountGovernanceException>(
                    () =>
                        service.ConfirmAsync(
                            db,
                            new ConfirmComplianceServiceAccountCommand(
                                target,
                                seeded.Profile.Id,
                                seeded.Profile.ConcurrencyToken,
                                "UnknownSubtype",
                                null)));

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);

        Assert.Equal(
            "service-account.subtype.invalid",
            exception.Code);
    }

    [Fact]
    public async Task Not_service_account_rejects_missing_reason()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Possible);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.ServiceAccounts.Exclude));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountGovernanceException>(
                    () =>
                        service.MarkNotServiceAccountAsync(
                            db,
                            new
                                MarkComplianceServiceAccountNotServiceAccountCommand(
                                    target,
                                    seeded.Profile.Id,
                                    seeded.Profile.ConcurrencyToken,
                                    " ")));

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);

        Assert.Equal(
            "service-account.reason.required",
            exception.Code);
    }

    [Fact]
    public async Task Confirm_requires_full_permission_dependency_ceiling()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Likely);

        var permissions =
            new HashSet<string>(
                StringComparer.Ordinal)
            {
                P.Workspace.View,
                P.ServiceAccounts.Confirm
            };

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                Security(
                    target,
                    Guid.NewGuid(),
                    target,
                    AccessPath.DirectMember,
                    accessGrantId:
                        null,
                    permissions));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountGovernanceException>(
                    () =>
                        service.ConfirmAsync(
                            db,
                            new ConfirmComplianceServiceAccountCommand(
                                target,
                                seeded.Profile.Id,
                                seeded.Profile.ConcurrencyToken,
                                ComplianceOperationsServiceAccountSubtypes
                                    .Automation,
                                null)));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "service-account.security.permission-denied",
            exception.Code);
    }

    [Fact]
    public async Task Target_mismatch_fails_closed()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Likely);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    P.ServiceAccounts.Confirm));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountGovernanceException>(
                    () =>
                        service.ConfirmAsync(
                            db,
                            new ConfirmComplianceServiceAccountCommand(
                                target,
                                seeded.Profile.Id,
                                seeded.Profile.ConcurrencyToken,
                                ComplianceOperationsServiceAccountSubtypes
                                    .Automation,
                                null)));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "service-account.security.target-denied",
            exception.Code);
    }

    [Fact]
    public async Task Provider_delegated_confirmation_preserves_grant_provenance()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var provider =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var accessGrantId =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Possible);

        var permissions =
            FullPermissions(
                P.ServiceAccounts.Confirm);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                Security(
                    target,
                    actor,
                    provider,
                    AccessPath.ProviderDelegated,
                    accessGrantId,
                    permissions));

        await service.ConfirmAsync(
            db,
            new ConfirmComplianceServiceAccountCommand(
                target,
                seeded.Profile.Id,
                seeded.Profile.ConcurrencyToken,
                ComplianceOperationsServiceAccountSubtypes
                    .Application,
                "Provider-reviewed account."));

        var history =
            Assert.Single(
                await db
                    .Set<
                        ComplianceServiceAccountClassificationHistory>()
                    .ToArrayAsync());

        Assert.Equal(
            provider,
            history.ActorOrganizationId);

        Assert.Equal(
            accessGrantId,
            history.AccessGrantId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            history.AccessPath);
    }

    [Fact]
    public async Task Reconfirming_same_canonical_state_is_no_op()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed,
                ComplianceOperationsServiceAccountSubtypes
                    .Integration);

        var token =
            seeded.Profile.ConcurrencyToken;

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.ServiceAccounts.Confirm));

        var result =
            await service.ConfirmAsync(
                db,
                new ConfirmComplianceServiceAccountCommand(
                    target,
                    seeded.Profile.Id,
                    token,
                    ComplianceOperationsServiceAccountSubtypes
                        .Integration,
                    "No state change."));

        Assert.Equal(
            token,
            result.ConcurrencyToken);

        Assert.Empty(
            await db
                .Set<
                    ComplianceServiceAccountClassificationHistory>()
                .ToArrayAsync());
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    $"step240gedb-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(
            options);
    }

    private static async Task<SeededProfile>
        SeedAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string detectionStatus,
            string? subtype = null)
    {
        var user =
            new ComplianceUser
            {
                TargetOrganizationId =
                    targetOrganizationId,

                DisplayName =
                    "Service Account Governance Test User",

                AggregateFingerprint =
                    new string(
                        'a',
                        64),

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow
            };

        var profile =
            new ComplianceServiceAccountProfile
            {
                TargetOrganizationId =
                    targetOrganizationId,

                ComplianceUserId =
                    user.Id,

                DetectionStatus =
                    detectionStatus,

                Subtype =
                    subtype,

                CandidateSignalsJson =
                    "[\"name-pattern\"]",

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ComplianceUser>()
            .Add(
                user);

        db.Set<ComplianceServiceAccountProfile>()
            .Add(
                profile);

        await db.SaveChangesAsync();

        return new(
            user,
            profile);
    }

    private static ICurrentSecurityContext
        DirectSecurity(
            Guid targetOrganizationId,
            Guid actorUserId,
            string permission) =>
        Security(
            targetOrganizationId,
            actorUserId,
            targetOrganizationId,
            AccessPath.DirectMember,
            accessGrantId:
                null,
            FullPermissions(
                permission));

    private static HashSet<string>
        FullPermissions(
            string permission) =>
        new(
            new[]
            {
                P.Workspace.View,
                P.ServiceAccounts.View,
                permission
            },
            StringComparer.Ordinal);

    private static ICurrentSecurityContext
        Security(
            Guid targetOrganizationId,
            Guid actorUserId,
            Guid actorOrganizationId,
            AccessPath accessPath,
            Guid? accessGrantId,
            IReadOnlySet<string> permissions)
    {
        return new StaticCurrentSecurityContext(
            new ActiveSecurityContext(
                actorUserId,
                targetOrganizationId,
                actorOrganizationId,
                AssessmentId:
                    null,
                accessPath,
                Designation:
                    null,
                accessGrantId,
                permissions));
    }

    private sealed class
        StaticCurrentSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public StaticCurrentSecurityContext(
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

    private sealed record SeededProfile(
        ComplianceUser User,
        ComplianceServiceAccountProfile Profile);
}