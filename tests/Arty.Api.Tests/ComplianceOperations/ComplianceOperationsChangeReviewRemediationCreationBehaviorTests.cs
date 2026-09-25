using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRemediationCreationBehaviorTests
{
    [Fact]
    public async Task
        Create_task_creates_canonical_target_task_and_declines_review()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        var baseConnection =
            RequirePostgreSqlConnection();

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection);

        await using var db =
            CreatePostgreSqlDb(
                database.ConnectionString);

        await db.Database
            .MigrateAsync();

        var target =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var actorOrganizationId =
            target;

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    userId,
                    actorOrganizationId,
                    assessmentId:
                        null,
                    ArtyPermissions.Work.Create,
                    ArtyPermissions.Work.View));

        var result =
            await service.CreateAndDeclineAsync(
                db,
                new
                    CreateAndDeclineComplianceChangeReviewRemediationCommand(
                        target,
                        review.Id,
                        review.ConcurrencyToken,
                        "The detected change requires remediation.",
                        ComplianceOperationsLinkedWorkKinds.Task,
                        Task:
                            new(
                                "Review privileged account change",
                                "Validate the source change and complete remediation.",
                                WorkItemPriorities.High,
                                OwnerUserId:
                                    null,
                                OwnerResourceRoleDefinitionId:
                                    null,
                                StartAtUtc:
                                    null,
                                DueAtUtc:
                                    DateTime.UtcNow
                                        .AddDays(7))));

        db.ChangeTracker.Clear();

        var task =
            await db
                .Set<AssessmentWorkItem>()
                .SingleAsync(
                    value =>
                        value.Id ==
                        result.LinkedWorkId);

        var persistedReview =
            await LoadReviewAsync(
                db,
                review.Id);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Task,
            result.LinkedWorkKind);

        Assert.Null(
            task.AssessmentId);

        Assert.False(
            string.IsNullOrWhiteSpace(
                task.WorkItemKey));

        Assert.Equal(
            result.Reference,
            task.WorkItemKey);

        Assert.Equal(
            WorkItemStatuses.Backlog,
            task.Status);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses.Declined,
            persistedReview.Status);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Task,
            persistedReview.LinkedWorkKind);

        Assert.Equal(
            task.Id,
            persistedReview.LinkedWorkId);

        var workHistory =
            await db
                .Set<AssessmentWorkItemHistory>()
                .Where(
                    value =>
                        value.WorkItemId ==
                        task.Id)
                .ToArrayAsync();

        Assert.Contains(
            workHistory,
            value =>
                value.ActorUserId ==
                    userId &&
                value.ActorOrganizationId ==
                    actorOrganizationId &&
                value.TargetOrganizationId ==
                    target);

        await AssertDecisionEventsAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Create_finding_creates_assessment_scoped_canonical_finding_and_declines_review()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        var baseConnection =
            RequirePostgreSqlConnection();

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection);

        await using var db =
            CreatePostgreSqlDb(
                database.ConnectionString);

        await db.Database
            .MigrateAsync();

        var target =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var actorOrganizationId =
            target;

        var assessment =
            AddAssessment(
                db);

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    userId,
                    actorOrganizationId,
                    assessmentId:
                        null,
                    ArtyPermissions.Finding.Create,
                    ArtyPermissions.Finding.View));

        var result =
            await service.CreateAndDeclineAsync(
                db,
                new
                    CreateAndDeclineComplianceChangeReviewRemediationCommand(
                        target,
                        review.Id,
                        review.ConcurrencyToken,
                        "The detected change requires a governed Finding.",
                        ComplianceOperationsLinkedWorkKinds.Finding,
                        Finding:
                            new(
                                assessment.Id,
                                "Unexpected privileged account change",
                                "The reviewed source change requires investigation and remediation.",
                                FindingTypeKeys.Gap,
                                "The change may alter authorized privileged access.",
                                "Validate the account and remediate unauthorized access.",
                                "High")));

        db.ChangeTracker.Clear();

        var finding =
            await db
                .Set<AssessmentFinding>()
                .SingleAsync(
                    value =>
                        value.Id ==
                        result.LinkedWorkId);

        var persistedReview =
            await LoadReviewAsync(
                db,
                review.Id);

        Assert.Equal(
            assessment.Id,
            finding.AssessmentId);

        Assert.Null(
            finding.AssessmentFrameworkNodeId);

        Assert.Equal(
            FindingLifecycleStates.Open,
            finding.LifecycleState);

        Assert.Equal(
            "ComplianceChangeReview",
            finding.SourceType);

        Assert.Equal(
            review.FriendlyNumber,
            finding.SourceReference);

        Assert.Equal(
            finding.ReferenceCode,
            result.Reference);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses.Declined,
            persistedReview.Status);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Finding,
            persistedReview.LinkedWorkKind);

        Assert.Equal(
            finding.Id,
            persistedReview.LinkedWorkId);

        var findingHistory =
            await db
                .Set<AssessmentFindingHistory>()
                .Where(
                    value =>
                        value.FindingId ==
                        finding.Id)
                .ToArrayAsync();

        Assert.Contains(
            findingHistory,
            value =>
                value.ActorUserId ==
                    userId &&
                value.ActorOrganizationId ==
                    actorOrganizationId &&
                value.TargetOrganizationId ==
                    target);

        await AssertDecisionEventsAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Create_poam_creates_canonical_plan_and_item_and_declines_review()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        var baseConnection =
            RequirePostgreSqlConnection();

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection);

        await using var db =
            CreatePostgreSqlDb(
                database.ConnectionString);

        await db.Database
            .MigrateAsync();

        var target =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var actorOrganizationId =
            target;

        var assessment =
            AddAssessment(
                db);

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    userId,
                    actorOrganizationId,
                    assessmentId:
                        null,
                    ArtyPermissions.Poam.Create,
                    ArtyPermissions.Poam.Manage,
                    ArtyPermissions.Poam.View));

        var result =
            await service.CreateAndDeclineAsync(
                db,
                new
                    CreateAndDeclineComplianceChangeReviewRemediationCommand(
                        target,
                        review.Id,
                        review.ConcurrencyToken,
                        "The detected change requires a POA&M.",
                        ComplianceOperationsLinkedWorkKinds.Poam,
                        Poam:
                            new(
                                assessment.Id,
                                "Remediate privileged account change",
                                "An unexpected privileged account change requires remediation.",
                                "Validate the access path, correct unauthorized access, and retain closure evidence.",
                                ResponsibleUserId:
                                    null,
                                ResponsibleParty:
                                    "Security Operations",
                                TargetCompletionDateUtc:
                                    DateTime.UtcNow
                                        .AddDays(30))));

        db.ChangeTracker.Clear();

        var item =
            await db
                .Set<AssessmentPoamItem>()
                .SingleAsync(
                    value =>
                        value.Id ==
                        result.LinkedWorkId);

        var plan =
            await db
                .Set<AssessmentPoamPlan>()
                .SingleAsync(
                    value =>
                        value.Id ==
                        item.PlanId);

        var persistedReview =
            await LoadReviewAsync(
                db,
                review.Id);

        Assert.Equal(
            assessment.Id,
            plan.AssessmentId);

        Assert.Equal(
            PoamPurposeKeys.Remediation,
            plan.PurposeKey);

        Assert.False(
            string.IsNullOrWhiteSpace(
                plan.PlanKey));

        Assert.Equal(
            plan.PlanKey,
            result.Reference);

        Assert.Equal(
            PoamItemStates.Open,
            item.Status);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses.Declined,
            persistedReview.Status);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Poam,
            persistedReview.LinkedWorkKind);

        Assert.Equal(
            item.Id,
            persistedReview.LinkedWorkId);

        var history =
            await db
                .Set<AssessmentPoamHistory>()
                .Where(
                    value =>
                        value.PlanId ==
                        plan.Id)
                .ToArrayAsync();

        Assert.Contains(
            history,
            value =>
                value.ActorUserId ==
                    userId &&
                value.ActorOrganizationId ==
                    actorOrganizationId &&
                value.TargetOrganizationId ==
                    target);

        await AssertDecisionEventsAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Task_creation_requires_canonical_work_create_permission_before_mutation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    target,
                    assessmentId:
                        null,
                    ArtyPermissions.Work.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.CreateAndDeclineAsync(
                            db,
                            new
                                CreateAndDeclineComplianceChangeReviewRemediationCommand(
                                    target,
                                    review.Id,
                                    review.ConcurrencyToken,
                                    "Remediation required.",
                                    ComplianceOperationsLinkedWorkKinds.Task,
                                    Task:
                                        new(
                                            "Unauthorized Task creation",
                                            null,
                                            WorkItemPriorities.Normal,
                                            null,
                                            null,
                                            null,
                                            null))));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "change-review.remediation-create.task-create-denied",
            exception.Code);

        await AssertNoRemediationMutationAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Finding_creation_requires_canonical_finding_create_permission_before_mutation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assessment =
            AddAssessment(
                db);

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    target,
                    assessmentId:
                        null,
                    ArtyPermissions.Finding.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.CreateAndDeclineAsync(
                            db,
                            new
                                CreateAndDeclineComplianceChangeReviewRemediationCommand(
                                    target,
                                    review.Id,
                                    review.ConcurrencyToken,
                                    "Remediation required.",
                                    ComplianceOperationsLinkedWorkKinds.Finding,
                                    Finding:
                                        new(
                                            assessment.Id,
                                            "Unauthorized Finding",
                                            "Finding creation must be denied."))));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "change-review.remediation-create.finding-create-denied",
            exception.Code);

        await AssertNoRemediationMutationAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Poam_creation_requires_canonical_manage_permission_before_mutation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assessment =
            AddAssessment(
                db);

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    target,
                    assessmentId:
                        null,
                    ArtyPermissions.Poam.Create,
                    ArtyPermissions.Poam.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.CreateAndDeclineAsync(
                            db,
                            new
                                CreateAndDeclineComplianceChangeReviewRemediationCommand(
                                    target,
                                    review.Id,
                                    review.ConcurrencyToken,
                                    "Remediation required.",
                                    ComplianceOperationsLinkedWorkKinds.Poam,
                                    Poam:
                                        new(
                                            assessment.Id,
                                            "Unauthorized POA&M",
                                            "Deficiency",
                                            "Remediation plan"))));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "change-review.remediation-create.poam-manage-denied",
            exception.Code);

        await AssertNoRemediationMutationAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Stale_change_review_concurrency_fails_before_remediation_creation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    target,
                    assessmentId:
                        null,
                    ArtyPermissions.Work.Create,
                    ArtyPermissions.Work.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.CreateAndDeclineAsync(
                            db,
                            new
                                CreateAndDeclineComplianceChangeReviewRemediationCommand(
                                    target,
                                    review.Id,
                                    Guid.NewGuid(),
                                    "Stale request must fail.",
                                    ComplianceOperationsLinkedWorkKinds.Task,
                                    Task:
                                        new(
                                            "Must not persist",
                                            null,
                                            WorkItemPriorities.Normal,
                                            null,
                                            null,
                                            null,
                                            null))));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "change-review.concurrency.stale",
            exception.Code);

        await AssertNoRemediationMutationAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Target_context_mismatch_fails_before_remediation_creation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var differentTarget =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    differentTarget,
                    Guid.NewGuid(),
                    differentTarget,
                    assessmentId:
                        null,
                    ArtyPermissions.Work.Create,
                    ArtyPermissions.Work.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.CreateAndDeclineAsync(
                            db,
                            new
                                CreateAndDeclineComplianceChangeReviewRemediationCommand(
                                    target,
                                    review.Id,
                                    review.ConcurrencyToken,
                                    "Cross-target request must fail.",
                                    ComplianceOperationsLinkedWorkKinds.Task,
                                    Task:
                                        new(
                                            "Must not persist",
                                            null,
                                            WorkItemPriorities.Normal,
                                            null,
                                            null,
                                            null,
                                            null))));

        Assert.Equal(
            StatusCodes.Status404NotFound,
            exception.StatusCode);

        Assert.Equal(
            "change-review.security.target-mismatch",
            exception.Code);

        await AssertNoRemediationMutationAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Assessment_narrowed_context_cannot_create_finding_in_another_assessment()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var authorizedAssessment =
            AddAssessment(
                db);

        var differentAssessment =
            AddAssessment(
                db);

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    target,
                    authorizedAssessment.Id,
                    ArtyPermissions.Finding.Create,
                    ArtyPermissions.Finding.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.CreateAndDeclineAsync(
                            db,
                            new
                                CreateAndDeclineComplianceChangeReviewRemediationCommand(
                                    target,
                                    review.Id,
                                    review.ConcurrencyToken,
                                    "Cross-assessment request must fail.",
                                    ComplianceOperationsLinkedWorkKinds.Finding,
                                    Finding:
                                        new(
                                            differentAssessment.Id,
                                            "Must not persist",
                                            "Cross-assessment mutation must be denied."))));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "change-review.remediation-create.assessment-scope-denied",
            exception.Code);

        await AssertNoRemediationMutationAsync(
            db,
            review.Id);
    }

    [Fact]
    public async Task
        Mixed_creation_payload_fails_before_any_canonical_remediation_mutation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var assessment =
            AddAssessment(
                db);

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    target,
                    assessmentId:
                        null,
                    ArtyPermissions.Work.Create,
                    ArtyPermissions.Work.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.CreateAndDeclineAsync(
                            db,
                            new
                                CreateAndDeclineComplianceChangeReviewRemediationCommand(
                                    target,
                                    review.Id,
                                    review.ConcurrencyToken,
                                    "Ambiguous payload must fail.",
                                    ComplianceOperationsLinkedWorkKinds.Task,
                                    Task:
                                        new(
                                            "Task payload",
                                            null,
                                            WorkItemPriorities.Normal,
                                            null,
                                            null,
                                            null,
                                            null),
                                    Finding:
                                        new(
                                            assessment.Id,
                                            "Unexpected extra Finding",
                                            "Only one creation payload may be supplied."))));

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);

        Assert.Equal(
            "change-review.remediation-create.input-invalid",
            exception.Code);

        await AssertNoRemediationMutationAsync(
            db,
            review.Id);
    }

    private static
        ComplianceOperationsChangeReviewRemediationCreationService
        CreateService(
            ActiveSecurityContext current)
    {
        var security =
            new StaticSecurityContext(
                current);

        return new
            ComplianceOperationsChangeReviewRemediationCreationService(
                security,
                new
                    ComplianceOperationsChangeReviewLifecycleService(
                        security),
                new WorkManagementTenantService(
                    security),
                new FindingTenantService(
                    security),
                new PoamTenantService(
                    security));
    }

    private static ActiveSecurityContext
        Context(
            Guid targetOrganizationId,
            Guid userId,
            Guid actorOrganizationId,
            Guid? assessmentId,
            params string[] additionalPermissions)
    {
        var permissions =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ChangeReviews.View,
                    P.ChangeReviews.Decline,
                    P.Users.View,
                    P.Users.ReviewChanges
                },
                StringComparer.Ordinal);

        foreach (
            var permission
            in additionalPermissions)
        {
            permissions.Add(
                permission);
        }

        return new ActiveSecurityContext(
            UserId:
                userId,
            TargetOrganizationId:
                targetOrganizationId,
            ActorOrganizationId:
                actorOrganizationId,
            AssessmentId:
                assessmentId,
            AccessPath:
                actorOrganizationId ==
                    targetOrganizationId
                    ? AccessPath.DirectMember
                    : AccessPath.ProviderDelegated,
            Designation:
                null,
            AccessGrantId:
                null,
            Permissions:
                permissions);
    }

    private static Assessment AddAssessment(
        TenantDbContext db)
    {
        var assessment =
            new Assessment
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Change Review Remediation Assessment",

                AssessmentType =
                    "Internal",

                Status =
                    "In Progress",

                WorkflowState =
                    "InProgress",

                IsFinalized =
                    false,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<Assessment>()
            .Add(
                assessment);

        return assessment;
    }

    private static ComplianceChangeReview AddReview(
        TenantDbContext db,
        Guid targetOrganizationId)
    {
        var now =
            DateTime.UtcNow;

        var subjectObjectId =
            Guid.NewGuid();

        var sourceObjectId =
            "user-" +
            Guid.NewGuid()
                .ToString("N");

        var contentFingerprint =
            Convert.ToHexString(
                    System.Security.Cryptography
                        .SHA256.HashData(
                            Guid.NewGuid()
                                .ToByteArray()))
                .ToLowerInvariant();

        var transitionFingerprint =
            Convert.ToHexString(
                    System.Security.Cryptography
                        .SHA256.HashData(
                            Guid.NewGuid()
                                .ToByteArray()))
                .ToLowerInvariant();

        var binding =
            new ComplianceSourceBinding
            {
                TargetOrganizationId =
                    targetOrganizationId,

                SourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                SourceAuthorityKey =
                    "step240obr34ed-fixture",

                ObjectKind =
                    ComplianceOperationsSourceObjectKinds
                        .User,

                SourceObjectId =
                    sourceObjectId,

                CanonicalObjectId =
                    subjectObjectId,

                BindingState =
                    ComplianceOperationsSourceBindingStates
                        .Bound,

                MatchMethod =
                    "RemediationBehaviorFixture",

                MatchConfidence =
                    100,

                LatestSourceModifiedAtUtc =
                    now,

                LatestObservedAtUtc =
                    now,

                LastContentFingerprint =
                    contentFingerprint,

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now
            };

        var observation =
            new ComplianceSourceObservation
            {
                TargetOrganizationId =
                    targetOrganizationId,

                SourceBindingId =
                    binding.Id,

                SourceKey =
                    binding.SourceKey,

                SourceAuthorityKey =
                    binding.SourceAuthorityKey,

                ObjectKind =
                    binding.ObjectKind,

                SourceObjectId =
                    binding.SourceObjectId,

                IdempotencyKey =
                    "remediation-observation-" +
                    Guid.NewGuid()
                        .ToString("N"),

                SourceEventId =
                    "event-" +
                    Guid.NewGuid()
                        .ToString("N"),

                SourceVersion =
                    "1",

                SourceModifiedAtUtc =
                    now,

                ObservedAtUtc =
                    now,

                IngestedAtUtc =
                    now,

                IsDeleted =
                    false,

                ContentFingerprint =
                    contentFingerprint,

                NormalizedPayloadJson =
                    """
                    {
                      "displayName": "Change Review remediation fixture",
                      "accountEnabled": true
                    }
                    """,

                TechnicalMetadataJson =
                    "{}"
            };

        const string beforeSnapshot =
            """
            {
              "privileged": false
            }
            """;

        const string afterSnapshot =
            """
            {
              "privileged": true
            }
            """;

        var change =
            new ComplianceNormalizedChange
            {
                TargetOrganizationId =
                    targetOrganizationId,

                IdempotencyKey =
                    "remediation-change-" +
                    Guid.NewGuid()
                        .ToString("N"),

                ChangeType =
                    "users.updated",

                CategoryKey =
                    ComplianceOperationsChangeCategories
                        .Users,

                SubjectObjectKind =
                    ComplianceOperationsSourceObjectKinds
                        .User,

                SubjectObjectId =
                    subjectObjectId,

                SourceKey =
                    binding.SourceKey,

                SourceAuthorityKey =
                    binding.SourceAuthorityKey,

                SourceBindingId =
                    binding.Id,

                TriggerObservationId =
                    observation.Id,

                BeforeSnapshotJson =
                    beforeSnapshot,

                AfterSnapshotJson =
                    afterSnapshot,

                TransitionFingerprint =
                    transitionFingerprint,

                DetectedAtUtc =
                    now,

                ProcessingState =
                    ComplianceOperationsNormalizedChangeStates
                        .Materialized,

                ProcessedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    now
            };

        var review =
            new ComplianceChangeReview
            {
                Id =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    targetOrganizationId,

                FriendlyNumber =
                    "CR-TEST-" +
                    Guid.NewGuid()
                        .ToString("N")[..8]
                        .ToUpperInvariant(),

                NormalizedChangeId =
                    change.Id,

                ChangeType =
                    change.ChangeType,

                CategoryKey =
                    change.CategoryKey,

                SubjectObjectKind =
                    change.SubjectObjectKind,

                SubjectObjectId =
                    change.SubjectObjectId,

                Title =
                    "User change requiring remediation",

                SourceKey =
                    change.SourceKey,

                SourceAuthorityKey =
                    change.SourceAuthorityKey,

                SourceBindingId =
                    binding.Id,

                BeforeObservationId =
                    null,

                TriggerObservationId =
                    observation.Id,

                DetectedAtUtc =
                    now,

                BeforeSnapshotJson =
                    beforeSnapshot,

                AfterSnapshotJson =
                    afterSnapshot,

                Status =
                    ComplianceOperationsChangeReviewStatuses
                        .Pending,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now
            };

        db.AddRange(
            binding,
            observation,
            change,
            review);

        return review;
    }
    private static async Task<
        ComplianceChangeReview>
        LoadReviewAsync(
            TenantDbContext db,
            Guid reviewId) =>
        await db
            .Set<ComplianceChangeReview>()
            .AsNoTracking()
            .SingleAsync(
                value =>
                    value.Id ==
                    reviewId);

    private static async Task
        AssertDecisionEventsAsync(
            TenantDbContext db,
            Guid reviewId)
    {
        var events =
            await db
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.ChangeReviewId ==
                        reviewId)
                .ToArrayAsync();

        Assert.Contains(
            events,
            value =>
                value.EventType ==
                ComplianceOperationsChangeReviewEventTypes
                    .LinkedWorkAssociated);

        Assert.Contains(
            events,
            value =>
                value.EventType ==
                ComplianceOperationsChangeReviewEventTypes
                    .Declined);
    }

    private static async Task
        AssertNoRemediationMutationAsync(
            TenantDbContext db,
            Guid reviewId)
    {
        db.ChangeTracker.Clear();

        Assert.Empty(
            await db
                .Set<AssessmentWorkItem>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Empty(
            await db
                .Set<AssessmentFinding>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Empty(
            await db
                .Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Empty(
            await db
                .Set<AssessmentPoamItem>()
                .AsNoTracking()
                .ToArrayAsync());

        Assert.Empty(
            await db
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.ChangeReviewId ==
                        reviewId)
                .ToArrayAsync());

        var review =
            await LoadReviewAsync(
                db,
                reviewId);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses.Pending,
            review.Status);

        Assert.Null(
            review.LinkedWorkKind);

        Assert.Null(
            review.LinkedWorkId);
    }

    private const string
        RequirePostgreSqlEnvironmentVariable =
            "ARTY_REQUIRE_POSTGRES_REGRESSION";

    private const string
        PostgreSqlConnectionEnvironmentVariable =
            "ARTY_STEP240EB2C3_POSTGRES";

    private static bool
        PostgreSqlRegressionIsRequired() =>
        string.Equals(
            Environment.GetEnvironmentVariable(
                RequirePostgreSqlEnvironmentVariable),
            "1",
            StringComparison.Ordinal);

    private static string
        RequirePostgreSqlConnection()
    {
        var value =
            Environment.GetEnvironmentVariable(
                PostgreSqlConnectionEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"{PostgreSqlConnectionEnvironmentVariable} must contain an administrative PostgreSQL connection when {RequirePostgreSqlEnvironmentVariable}=1.");
        }

        return value;
    }

    private static TenantDbContext
        CreatePostgreSqlDb(
            string connectionString)
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseNpgsql(
                    connectionString)
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed class
        TemporaryPostgreSqlDatabase
        : IAsyncDisposable
    {
        private readonly string
            _adminConnectionString;

        private readonly string
            _databaseName;

        private bool
            _disposed;

        private TemporaryPostgreSqlDatabase(
            string adminConnectionString,
            string databaseName,
            string connectionString)
        {
            _adminConnectionString =
                adminConnectionString;

            _databaseName =
                databaseName;

            ConnectionString =
                connectionString;
        }

        public string ConnectionString
        {
            get;
        }

        public static async Task<
            TemporaryPostgreSqlDatabase>
            CreateAsync(
                string baseConnectionString)
        {
            var databaseName =
                "arty_step240obr34ed_" +
                Guid.NewGuid()
                    .ToString("N");

            var adminBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Database =
                        "postgres",

                    Pooling =
                        false
                };

            var tenantBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Database =
                        databaseName,

                    Pooling =
                        false
                };

            await using (
                var connection =
                    new NpgsqlConnection(
                        adminBuilder.ConnectionString))
            {
                await connection.OpenAsync();

                await using var command =
                    connection.CreateCommand();

                command.CommandText =
                    $"""
                    CREATE DATABASE "{databaseName}";
                    """;

                await command.ExecuteNonQueryAsync();
            }

            return new(
                adminBuilder.ConnectionString,
                databaseName,
                tenantBuilder.ConnectionString);
        }

        public async ValueTask
            DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed =
                true;

            NpgsqlConnection.ClearAllPools();

            await using var connection =
                new NpgsqlConnection(
                    _adminConnectionString);

            await connection.OpenAsync();

            await using var command =
                connection.CreateCommand();

            command.CommandText =
                $"""
                DROP DATABASE
                IF EXISTS "{_databaseName}"
                WITH (FORCE);
                """;

            await command.ExecuteNonQueryAsync();
        }
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "change-review-remediation-create-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed class StaticSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public StaticSecurityContext(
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
}