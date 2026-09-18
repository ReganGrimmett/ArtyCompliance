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

    [Fact]
    public async Task
        Govern_updates_metadata_and_appends_attributed_history()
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
                    .Automation);

        var businessOwner =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Possible);

        var technicalOwner =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Possible);

        var originalToken =
            seeded.Profile.ConcurrencyToken;

        var expiration =
            DateTime.UtcNow.AddDays(
                90);

        var nextReview =
            DateTime.UtcNow.AddDays(
                30);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    actor,
                    P.ServiceAccounts.Govern));

        var result =
            await service.GovernAsync(
                db,
                new GovernComplianceServiceAccountCommand(
                    target,
                    seeded.Profile.Id,
                    originalToken,
                    "Runs nightly compliance automation.",
                    businessOwner.User.Id,
                    technicalOwner.User.Id,
                    "Arty Compliance Worker",
                    false,
                    "Privileged",
                    [
                        "Entra",
                        "Azure",
                        "Entra"
                    ],
                    expiration,
                    "Monthly",
                    nextReview,
                    "Reviewed with platform engineering.",
                    "Interactive sign-in prohibited by design.",
                    "Initial Service Account governance baseline."));

        Assert.Equal(
            "Runs nightly compliance automation.",
            result.Purpose);

        Assert.Equal(
            businessOwner.User.Id,
            result.BusinessOwnerUserId);

        Assert.Equal(
            technicalOwner.User.Id,
            result.TechnicalOwnerUserId);

        Assert.Equal(
            "Arty Compliance Worker",
            result.AssociatedApplicationService);

        Assert.Equal(
            false,
            result.InteractiveSignInAllowed);

        Assert.Equal(
            "Privileged",
            result.ExpectedPrivilegeLevel);

        Assert.Equal(
            new[]
            {
                "Azure",
                "Entra"
            },
            result.ExpectedSystems);

        Assert.Equal(
            expiration,
            result.ExpirationOrReviewDateUtc);

        Assert.Equal(
            "Monthly",
            result.ReviewCadence);

        Assert.Equal(
            nextReview,
            result.NextReviewAtUtc);

        Assert.NotNull(
            result.LastReviewedAtUtc);

        Assert.NotEqual(
            originalToken,
            result.ConcurrencyToken);

        var history =
            Assert.Single(
                await db
                    .Set<
                        ComplianceServiceAccountGovernanceHistory>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            seeded.Profile.Id,
            history.ComplianceServiceAccountProfileId);

        Assert.Equal(
            seeded.User.Id,
            history.ComplianceUserId);

        Assert.Equal(
            actor,
            history.ChangedByUserId);

        Assert.Equal(
            target,
            history.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            history.AccessPath);

        Assert.Null(
            history.AccessGrantId);

        Assert.Equal(
            "Initial Service Account governance baseline.",
            history.Reason);

        Assert.Contains(
            "Runs nightly compliance automation.",
            history.AfterSnapshotJson,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Runs nightly compliance automation.",
            history.BeforeSnapshotJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        Govern_semantic_noop_does_not_rotate_token_or_append_history()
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
                    .Automation);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.ServiceAccounts.Govern));

        var first =
            await service.GovernAsync(
                db,
                new GovernComplianceServiceAccountCommand(
                    target,
                    seeded.Profile.Id,
                    seeded.Profile.ConcurrencyToken,
                    "Automated reporting account.",
                    null,
                    null,
                    "Reporting",
                    false,
                    "Standard",
                    [
                        "Entra"
                    ],
                    null,
                    "Quarterly",
                    null,
                    "Governed.",
                    null,
                    "Initial governance."));

        var historyCount =
            await db
                .Set<
                    ComplianceServiceAccountGovernanceHistory>()
                .CountAsync();

        var second =
            await service.GovernAsync(
                db,
                new GovernComplianceServiceAccountCommand(
                    target,
                    seeded.Profile.Id,
                    first.ConcurrencyToken,
                    "Automated reporting account.",
                    null,
                    null,
                    "Reporting",
                    false,
                    "Standard",
                    [
                        "Entra",
                        "Entra"
                    ],
                    null,
                    "Quarterly",
                    null,
                    "Governed.",
                    null,
                    "Different reason on semantic no-op."));

        Assert.Equal(
            first.ConcurrencyToken,
            second.ConcurrencyToken);

        Assert.Equal(
            historyCount,
            await db
                .Set<
                    ComplianceServiceAccountGovernanceHistory>()
                .CountAsync());
    }

    [Fact]
    public async Task
        Govern_rejects_cross_target_owner()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var foreignTarget =
            Guid.NewGuid();

        var seeded =
            await SeedAsync(
                db,
                target,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Likely);

        var foreignOwner =
            await SeedAsync(
                db,
                foreignTarget,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Possible);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.ServiceAccounts.Govern));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountGovernanceException>(
                    () =>
                        service.GovernAsync(
                            db,
                            new GovernComplianceServiceAccountCommand(
                                target,
                                seeded.Profile.Id,
                                seeded.Profile.ConcurrencyToken,
                                "Purpose",
                                foreignOwner.User.Id,
                                null,
                                null,
                                null,
                                null,
                                [],
                                null,
                                null,
                                null,
                                null,
                                null,
                                null)));

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);

        Assert.Equal(
            "service-account.owner.not-found",
            exception.Code);
    }

    [Fact]
    public async Task
        Govern_rejects_stale_concurrency_token()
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
                    P.ServiceAccounts.Govern));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountGovernanceException>(
                    () =>
                        service.GovernAsync(
                            db,
                            new GovernComplianceServiceAccountCommand(
                                target,
                                seeded.Profile.Id,
                                Guid.NewGuid(),
                                "Purpose",
                                null,
                                null,
                                null,
                                null,
                                null,
                                [],
                                null,
                                null,
                                null,
                                null,
                                null,
                                null)));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "service-account.concurrency.stale",
            exception.Code);
    }

    [Fact]
    public async Task
        Provider_delegated_governance_preserves_grant_provenance()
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
                    .Confirmed,
                ComplianceOperationsServiceAccountSubtypes
                    .Integration);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                Security(
                    target,
                    actor,
                    provider,
                    AccessPath.ProviderDelegated,
                    accessGrantId,
                    FullPermissions(
                        P.ServiceAccounts.Govern)));

        await service.GovernAsync(
            db,
            new GovernComplianceServiceAccountCommand(
                target,
                seeded.Profile.Id,
                seeded.Profile.ConcurrencyToken,
                "Provider-managed integration.",
                null,
                null,
                "Provider Integration",
                false,
                "Standard",
                [
                    "Entra"
                ],
                null,
                "Monthly",
                null,
                "Reviewed by delegated provider.",
                null,
                "Delegated governance update."));

        var history =
            Assert.Single(
                await db
                    .Set<
                        ComplianceServiceAccountGovernanceHistory>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            actor,
            history.ChangedByUserId);

        Assert.Equal(
            provider,
            history.ActorOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated.ToString(),
            history.AccessPath);

        Assert.Equal(
            accessGrantId,
            history.AccessGrantId);
    }
    [Fact]
    public async Task
        Govern_queues_service_account_governance_change_with_history_lineage()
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
                    .Automation);

        var service =
            new ComplianceOperationsServiceAccountGovernanceService(
                DirectSecurity(
                    target,
                    Guid.NewGuid(),
                    P.ServiceAccounts.Govern));

        var first =
            await service.GovernAsync(
                db,
                new GovernComplianceServiceAccountCommand(
                    target,
                    seeded.Profile.Id,
                    seeded.Profile.ConcurrencyToken,
                    "Lineage test purpose.",
                    null,
                    null,
                    "Lineage Test",
                    false,
                    "Standard",
                    [
                        "Entra"
                    ],
                    null,
                    "Quarterly",
                    null,
                    "Lineage test.",
                    null,
                    "Governance lineage test."));

        var history =
            Assert.Single(
                await db
                    .Set<
                        ComplianceServiceAccountGovernanceHistory>()
                    .AsNoTracking()
                    .ToArrayAsync());

        var change =
            Assert.Single(
                await db
                    .Set<ComplianceNormalizedChange>()
                    .AsNoTracking()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsServiceAccountGovernanceChangeContracts
                .ChangeType,
            change.ChangeType);

        Assert.Equal(
            ComplianceOperationsChangeCategories.ServiceAccounts,
            change.CategoryKey);

        Assert.Equal(
            history.Id,
            change.ServiceAccountGovernanceHistoryId);

        Assert.Null(
            change.SoftwareGovernanceHistoryId);

        Assert.Null(
            change.AutomationConditionId);

        Assert.Null(
            change.SourceBindingId);

        Assert.Null(
            change.BeforeObservationId);

        Assert.Null(
            change.TriggerObservationId);

        Assert.Equal(
            seeded.User.Id,
            change.SubjectObjectId);

        Assert.Equal(
            ComplianceOperationsSourceObjectKinds.User,
            change.SubjectObjectKind);

        Assert.Equal(
            ComplianceOperationsServiceAccountGovernanceChangeContracts
                .SourceKey,
            change.SourceKey);

        Assert.Equal(
            ComplianceOperationsServiceAccountGovernanceChangeContracts
                .SourceAuthorityKey,
            change.SourceAuthorityKey);

        Assert.Equal(
            ComplianceOperationsNormalizedChangeStates.Pending,
            change.ProcessingState);

        Assert.True(
            ComplianceOperationsServiceAccountGovernanceChangeContracts
                .IsServiceAccountGovernanceLineage(
                    change));

        /*
         * Same semantic state with a different audit reason remains
         * a true no-op and must not manufacture another history row
         * or normalized Change.
         */
        await service.GovernAsync(
            db,
            new GovernComplianceServiceAccountCommand(
                target,
                seeded.Profile.Id,
                first.ConcurrencyToken,
                "Lineage test purpose.",
                null,
                null,
                "Lineage Test",
                false,
                "Standard",
                [
                    "Entra",
                    "Entra"
                ],
                null,
                "Quarterly",
                null,
                "Lineage test.",
                null,
                "No-op retry."));

        Assert.Equal(
            1,
            await db
                .Set<
                    ComplianceServiceAccountGovernanceHistory>()
                .CountAsync());

        Assert.Equal(
            1,
            await db
                .Set<ComplianceNormalizedChange>()
                .CountAsync());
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