using System.Security.Cryptography;
using System.Text;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewLifecycleTests
{
    [Fact]
    public async Task
        Approve_disposes_item_and_starts_review()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                itemCount:
                    1);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute));

        var result =
            await service.DispositionAsync(
                db,
                new
                    DispositionComplianceScheduledReviewItemCommand(
                        target,
                        fixture.Review.Id,
                        fixture.Items[0].Id,
                        fixture.Review.ConcurrencyToken,
                        fixture.Items[0].ConcurrencyToken,
                        ComplianceOperationsScheduledReviewItemDispositions
                            .Approved,
                        "Reviewed."));

        Assert.Equal(
            ComplianceOperationsScheduledReviewItemDispositions
                .Approved,
            result.Disposition);

        Assert.Equal(
            ComplianceOperationsScheduledReviewStatuses
                .InProgress,
            result.ReviewStatus);

        var review =
            await db.Set<ComplianceScheduledReview>()
                .AsNoTracking()
                .SingleAsync();

        Assert.NotNull(
            review.StartedAtUtc);

        var item =
            await db.Set<ComplianceScheduledReviewItem>()
                .AsNoTracking()
                .SingleAsync();

        Assert.NotNull(
            item.DispositionByUserId);

        Assert.Equal(
            target,
            item.ActorOrganizationId);

        Assert.Single(
            await db.Set<ComplianceScheduledReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.EventType ==
                        ComplianceOperationsScheduledReviewEventTypes
                            .ItemDispositioned)
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Exception_requires_reason()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.DispositionAsync(
                            db,
                            new
                                DispositionComplianceScheduledReviewItemCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Items[0].Id,
                                    fixture.Review.ConcurrencyToken,
                                    fixture.Items[0].ConcurrencyToken,
                                    ComplianceOperationsScheduledReviewItemDispositions
                                        .Exception,
                                    " ")));

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);

        Assert.Equal(
            "scheduled-review.exception.reason-required",
            exception.Code);
    }

    [Fact]
    public async Task
        Exception_without_remediation_is_valid()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute));

        var result =
            await service.DispositionAsync(
                db,
                new
                    DispositionComplianceScheduledReviewItemCommand(
                        target,
                        fixture.Review.Id,
                        fixture.Items[0].Id,
                        fixture.Review.ConcurrencyToken,
                        fixture.Items[0].ConcurrencyToken,
                        ComplianceOperationsScheduledReviewItemDispositions
                            .Exception,
                        "Documented exception."));

        Assert.Equal(
            ComplianceOperationsScheduledReviewItemDispositions
                .Exception,
            result.Disposition);

        Assert.Null(
            result.LinkedWorkKind);

        Assert.Null(
            result.LinkedWorkId);
    }

    [Fact]
    public async Task
        Exception_can_link_open_task_when_actor_can_view_tasks()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        var task =
            new AssessmentWorkItem
            {
                WorkItemKey =
                    $"TASK-{Guid.NewGuid():N}",
                Title =
                    "Scheduled Review remediation",
                Status =
                    "Open",
                Priority =
                    "Medium",
                IsArchived =
                    false,
                CreatedByUserId =
                    Guid.NewGuid(),
                CreatedAtUtc =
                    DateTime.UtcNow,
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentWorkItem>()
            .Add(task);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute,
                    ArtyPermissions.Work.View));

        var result =
            await service.DispositionAsync(
                db,
                new
                    DispositionComplianceScheduledReviewItemCommand(
                        target,
                        fixture.Review.Id,
                        fixture.Items[0].Id,
                        fixture.Review.ConcurrencyToken,
                        fixture.Items[0].ConcurrencyToken,
                        ComplianceOperationsScheduledReviewItemDispositions
                            .Exception,
                        "Open remediation is required.",
                        ComplianceOperationsLinkedWorkKinds
                            .Task,
                        task.Id));

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds
                .Task,
            result.LinkedWorkKind);

        Assert.Equal(
            task.Id,
            result.LinkedWorkId);
    }

    [Fact]
    public async Task
        Exception_remediation_requires_domain_view_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        var task =
            new AssessmentWorkItem
            {
                WorkItemKey =
                    $"TASK-{Guid.NewGuid():N}",
                Title =
                    "Restricted remediation",
                Status =
                    "Open",
                Priority =
                    "Medium",
                CreatedByUserId =
                    Guid.NewGuid(),
                CreatedAtUtc =
                    DateTime.UtcNow,
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentWorkItem>()
            .Add(task);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.DispositionAsync(
                            db,
                            new
                                DispositionComplianceScheduledReviewItemCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Items[0].Id,
                                    fixture.Review.ConcurrencyToken,
                                    fixture.Items[0].ConcurrencyToken,
                                    ComplianceOperationsScheduledReviewItemDispositions
                                        .Exception,
                                    "Remediation.",
                                    ComplianceOperationsLinkedWorkKinds
                                        .Task,
                                    task.Id)));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "scheduled-review.exception.remediation-permission-denied",
            exception.Code);
    }

    [Fact]
    public async Task
        Approval_cannot_carry_exception_remediation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.DispositionAsync(
                            db,
                            new
                                DispositionComplianceScheduledReviewItemCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Items[0].Id,
                                    fixture.Review.ConcurrencyToken,
                                    fixture.Items[0].ConcurrencyToken,
                                    ComplianceOperationsScheduledReviewItemDispositions
                                        .Approved,
                                    null,
                                    ComplianceOperationsLinkedWorkKinds
                                        .Task,
                                    Guid.NewGuid())));

        Assert.Equal(
            "scheduled-review.item.approval-remediation-not-allowed",
            exception.Code);
    }

    [Fact]
    public async Task
        Stale_review_concurrency_is_rejected()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.DispositionAsync(
                            db,
                            new
                                DispositionComplianceScheduledReviewItemCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Items[0].Id,
                                    Guid.NewGuid(),
                                    fixture.Items[0].ConcurrencyToken,
                                    ComplianceOperationsScheduledReviewItemDispositions
                                        .Approved,
                                    null)));

        Assert.Equal(
            "scheduled-review.concurrency.stale",
            exception.Code);
    }

    [Fact]
    public async Task
        Stale_item_concurrency_is_rejected()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.DispositionAsync(
                            db,
                            new
                                DispositionComplianceScheduledReviewItemCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Items[0].Id,
                                    fixture.Review.ConcurrencyToken,
                                    Guid.NewGuid(),
                                    ComplianceOperationsScheduledReviewItemDispositions
                                        .Approved,
                                    null)));

        Assert.Equal(
            "scheduled-review.item.concurrency.stale",
            exception.Code);
    }

    [Fact]
    public async Task
        Execute_requires_subject_certification_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        await db.SaveChangesAsync();

        var permissions =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ScheduledReviews.View,
                    P.ScheduledReviews.Execute,
                    P.Users.View
                },
                StringComparer.Ordinal);

        var current =
            new ActiveSecurityContext(
                Guid.NewGuid(),
                target,
                target,
                null,
                AccessPath.DirectMember,
                null,
                null,
                permissions);

        var service =
            CreateService(
                current);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.DispositionAsync(
                            db,
                            new
                                DispositionComplianceScheduledReviewItemCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Items[0].Id,
                                    fixture.Review.ConcurrencyToken,
                                    fixture.Items[0].ConcurrencyToken,
                                    ComplianceOperationsScheduledReviewItemDispositions
                                        .Approved,
                                    null)));

        Assert.Equal(
            "scheduled-review.security.subject-denied",
            exception.Code);
    }

    [Fact]
    public async Task
        Completed_review_rejects_further_item_mutation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        fixture.Review.Status =
            ComplianceOperationsScheduledReviewStatuses
                .Completed;

        fixture.Review.CompletedAtUtc =
            DateTime.UtcNow;

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.DispositionAsync(
                            db,
                            new
                                DispositionComplianceScheduledReviewItemCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Items[0].Id,
                                    fixture.Review.ConcurrencyToken,
                                    fixture.Items[0].ConcurrencyToken,
                                    ComplianceOperationsScheduledReviewItemDispositions
                                        .Approved,
                                    null)));

        Assert.Equal(
            "scheduled-review.lifecycle.terminal",
            exception.Code);
    }

    [Fact]
    public async Task
        Bulk_approve_is_partial_success_for_stale_items()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                2);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute,
                    P.ScheduledReviews.BulkApprove));

        var result =
            await service.BulkApproveAsync(
                db,
                new
                    BulkApproveComplianceScheduledReviewItemsCommand(
                        target,
                        fixture.Review.Id,
                        fixture.Review.ConcurrencyToken,
                        new[]
                        {
                            new
                                BulkApproveComplianceScheduledReviewItemCommand(
                                    fixture.Items[0].Id,
                                    fixture.Items[0].ConcurrencyToken),
                            new
                                BulkApproveComplianceScheduledReviewItemCommand(
                                    fixture.Items[1].Id,
                                    Guid.NewGuid())
                        }));

        Assert.Equal(
            2,
            result.RequestedCount);

        Assert.Equal(
            1,
            result.SucceededCount);

        Assert.Equal(
            1,
            result.FailedCount);

        Assert.Equal(
            "scheduled-review.item.concurrency.stale",
            result.Items[1].ErrorCode);

        Assert.Single(
            await db.Set<ComplianceScheduledReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.EventType ==
                        ComplianceOperationsScheduledReviewEventTypes
                            .BulkDispositioned)
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Bulk_approve_rejects_duplicate_item_ids()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute,
                    P.ScheduledReviews.BulkApprove));

        var duplicate =
            new
                BulkApproveComplianceScheduledReviewItemCommand(
                    fixture.Items[0].Id,
                    fixture.Items[0].ConcurrencyToken);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.BulkApproveAsync(
                            db,
                            new
                                BulkApproveComplianceScheduledReviewItemsCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Review.ConcurrencyToken,
                                    new[]
                                    {
                                        duplicate,
                                        duplicate
                                    })));

        Assert.Equal(
            "scheduled-review.bulk.duplicate-item",
            exception.Code);
    }

    [Fact]
    public async Task
        Attestation_is_blocked_while_items_are_pending()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                1);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ScheduledReviews.Execute,
                    P.ScheduledReviews.Attest));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.AttestAsync(
                            db,
                            new
                                AttestComplianceScheduledReviewCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Review.ConcurrencyToken,
                                    "I attest to this review.")));

        Assert.Equal(
            "scheduled-review.attestation.pending-items",
            exception.Code);
    }

    [Fact]
    public async Task
        Attestation_completes_with_immutable_fingerprinted_snapshot()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                2);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    actor,
                    P.ScheduledReviews.Execute,
                    P.ScheduledReviews.Attest));

        var first =
            await service.DispositionAsync(
                db,
                new
                    DispositionComplianceScheduledReviewItemCommand(
                        target,
                        fixture.Review.Id,
                        fixture.Items[0].Id,
                        fixture.Review.ConcurrencyToken,
                        fixture.Items[0].ConcurrencyToken,
                        ComplianceOperationsScheduledReviewItemDispositions
                            .Approved,
                        "Certified."));

        db.ChangeTracker.Clear();

        var secondItem =
            await db.Set<ComplianceScheduledReviewItem>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            fixture.Items[1].Id);

        var second =
            await service.DispositionAsync(
                db,
                new
                    DispositionComplianceScheduledReviewItemCommand(
                        target,
                        fixture.Review.Id,
                        secondItem.Id,
                        first.ReviewConcurrencyToken,
                        secondItem.ConcurrencyToken,
                        ComplianceOperationsScheduledReviewItemDispositions
                            .Exception,
                        "Approved exception."));

        db.ChangeTracker.Clear();

        var result =
            await service.AttestAsync(
                db,
                new
                    AttestComplianceScheduledReviewCommand(
                        target,
                        fixture.Review.Id,
                        second.ReviewConcurrencyToken,
                        "I attest that all certification items have been reviewed."));

        Assert.Equal(
            ComplianceOperationsScheduledReviewStatuses
                .Completed,
            result.Status);

        Assert.Equal(
            1,
            result.ApprovedCount);

        Assert.Equal(
            1,
            result.ExceptionCount);

        Assert.Equal(
            64,
            result.SnapshotFingerprint.Length);

        var persisted =
            await db.Set<ComplianceScheduledReview>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            fixture.Review.Id);

        Assert.NotNull(
            persisted.AttestationJson);

        Assert.Equal(
            1,
            persisted.AttestationSnapshotSchemaVersion);

        Assert.Equal(
            persisted.AttestationSnapshotFingerprint,
            Convert
                .ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(
                            persisted.AttestationJson!)))
                .ToLowerInvariant());

        Assert.Equal(
            actor,
            persisted.AttestedByUserId);

        Assert.Single(
            await db.Set<ComplianceScheduledReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.EventType ==
                        ComplianceOperationsScheduledReviewEventTypes
                            .Attested)
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Attestation_requires_subject_certification_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var fixture =
            AddReview(
                db,
                target,
                0);

        await db.SaveChangesAsync();

        var permissions =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ScheduledReviews.View,
                    P.ScheduledReviews.Execute,
                    P.ScheduledReviews.Attest,
                    P.Users.View
                },
                StringComparer.Ordinal);

        var current =
            new ActiveSecurityContext(
                Guid.NewGuid(),
                target,
                target,
                null,
                AccessPath.DirectMember,
                null,
                null,
                permissions);

        var service =
            CreateService(
                current);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsScheduledReviewLifecycleException>(
                    () =>
                        service.AttestAsync(
                            db,
                            new
                                AttestComplianceScheduledReviewCommand(
                                    target,
                                    fixture.Review.Id,
                                    fixture.Review.ConcurrencyToken,
                                    "Attestation.")));

        Assert.Equal(
            "scheduled-review.security.subject-denied",
            exception.Code);
    }

    private static
        ComplianceOperationsScheduledReviewLifecycleService
        CreateService(
            ActiveSecurityContext current) =>
        new(
            new StaticSecurityContext(
                current));

    private static ActiveSecurityContext Context(
        Guid targetOrganizationId,
        Guid userId,
        params string[] permissions)
    {
        var grants =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ScheduledReviews.View,
                    P.Users.View,
                    P.Users.Certify
                },
                StringComparer.Ordinal);

        foreach (var permission in permissions)
        {
            grants.Add(
                permission);
        }

        return new ActiveSecurityContext(
            userId,
            targetOrganizationId,
            targetOrganizationId,
            null,
            AccessPath.DirectMember,
            null,
            null,
            grants);
    }

    private static ReviewFixture AddReview(
        TenantDbContext db,
        Guid targetOrganizationId,
        int itemCount)
    {
        var now =
            DateTime.UtcNow;

        var scheduleId =
            Guid.NewGuid();

        var schedule =
            new ComplianceScheduledReviewScheduleVersion
            {
                TargetOrganizationId =
                    targetOrganizationId,
                ReviewScheduleId =
                    scheduleId,
                SourceSettingsVersion =
                    1,
                VersionNumber =
                    1,
                DefinitionFingerprint =
                    new string(
                        'a',
                        64),
                Name =
                    "Lifecycle Review",
                ScopeKey =
                    ComplianceScheduledReviewScopeKeys.Users,
                ResponsibilityArea =
                    ComplianceScheduledReviewScopeKeys.Users,
                RecurrenceRule =
                    "FREQ=WEEKLY",
                RecurrenceAnchorUtc =
                    now,
                TimeZoneId =
                    "UTC",
                DueAfterDays =
                    7,
                ScopeFilterJson =
                    "{}",
                IsEnabled =
                    true,
                DefinitionJson =
                    "{}",
                CreatedAtUtc =
                    now
            };

        var review =
            new ComplianceScheduledReview
            {
                TargetOrganizationId =
                    targetOrganizationId,
                FriendlyNumber =
                    "SR-000001",
                ReviewScheduleId =
                    scheduleId,
                ScheduleVersionId =
                    schedule.Id,
                OccurrenceKey =
                    now.ToString(
                        "O"),
                Title =
                    "Lifecycle Review",
                ScopeKey =
                    ComplianceScheduledReviewScopeKeys.Users,
                ResponsibilityArea =
                    ComplianceScheduledReviewScopeKeys.Users,
                Status =
                    ComplianceOperationsScheduledReviewStatuses
                        .Pending,
                ScheduledForUtc =
                    now,
                DueAtUtc =
                    now.AddDays(
                        7),
                GeneratedAtUtc =
                    now,
                ConcurrencyToken =
                    Guid.NewGuid(),
                CreatedAtUtc =
                    now,
                UpdatedAtUtc =
                    now
            };

        var items =
            Enumerable.Range(
                    0,
                    itemCount)
                .Select(
                    index =>
                        new ComplianceScheduledReviewItem
                        {
                            TargetOrganizationId =
                                targetOrganizationId,
                            ScheduledReviewId =
                                review.Id,
                            ScopeKey =
                                ComplianceScheduledReviewScopeKeys
                                    .Users,
                            SubjectKind =
                                ComplianceScheduledReviewSubjectKinds
                                    .User,
                            SubjectObjectId =
                                Guid.NewGuid(),
                            SourceVersion =
                                index + 1,
                            SourceConcurrencyToken =
                                Guid.NewGuid(),
                            SnapshotSchemaVersion =
                                1,
                            SnapshotFingerprint =
                                new string(
                                    (char)('b' + index),
                                    64),
                            SnapshotJson =
                                $$"""{"sequence":{{index}}}""",
                            Disposition =
                                ComplianceOperationsScheduledReviewItemDispositions
                                    .Pending,
                            ConcurrencyToken =
                                Guid.NewGuid(),
                            CreatedAtUtc =
                                now,
                            UpdatedAtUtc =
                                now
                        })
                .ToArray();

        db.Set<
                ComplianceScheduledReviewScheduleVersion>()
            .Add(
                schedule);

        db.Set<ComplianceScheduledReview>()
            .Add(
                review);

        db.Set<ComplianceScheduledReviewItem>()
            .AddRange(
                items);

        return new(
            review,
            items);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240fdb-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed record ReviewFixture(
        ComplianceScheduledReview Review,
        ComplianceScheduledReviewItem[] Items);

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