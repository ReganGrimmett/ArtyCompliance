using System.Globalization;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Assurance;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Execution;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.Ssp;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Api.Services;
using Arty.Application.Productivity;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Productivity;

public sealed class Step180TenantService
{
    private static readonly TimeSpan
        NotificationHorizon =
            TimeSpan.FromDays(7);

    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly AssessmentExecutionTenantService
        _execution;

    public Step180TenantService(
        ICurrentSecurityContext securityContext,
        AssessmentExecutionTenantService execution)
    {
        _securityContext =
            securityContext;

        _execution =
            execution;
    }

    public async Task<Step180SearchResult>
        SearchAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            string? query,
            int take,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Search.View);

        var normalizedQuery =
            Rule(
                () =>
                    Step180Rules
                        .NormalizeSearchQuery(
                            query));

        var normalizedLower =
            normalizedQuery
                .ToLowerInvariant();

        var boundedTake =
            Step180Rules.BoundedTake(
                take);

        var results =
            new List<Step180SearchItemResult>();

        if (
            current.HasPermission(
                ArtyPermissions.Assessment.View)
        )
        {
            var assessments =
                db.Assessments
                    .AsNoTracking()
                    .AsQueryable();

            if (assessmentId.HasValue)
            {
                assessments =
                    assessments.Where(
                        x =>
                            x.Id ==
                            assessmentId.Value);
            }

            results.AddRange(
                await assessments
                    .Where(
                        x =>
                            x.Name
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            (
                                x.Description != null &&
                                x.Description
                                    .ToLower()
                                    .Contains(
                                        normalizedLower)
                            ))
                    .OrderBy(x => x.Name)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "Assessment",
                                x.Id,
                                x.Id,
                                x.Name,
                                x.Framework,
                                x.Status,
                                x.AssessmentDate))
                    .ToListAsync(
                        cancellationToken));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Artifact.View)
        )
        {
            var artifacts =
                db.Set<Artifact>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !x.IsDeleted && !x.IsArchived &&
                            (
                                !assessmentId.HasValue ||
                                x.AssessmentId ==
                                    assessmentId.Value
                            ));

            results.AddRange(
                await artifacts
                    .Where(
                        x =>
                            x.Name
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            (
                                x.Description != null &&
                                x.Description
                                    .ToLower()
                                    .Contains(
                                        normalizedLower)
                            ))
                    .OrderBy(x => x.Name)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "Artifact",
                                x.Id,
                                x.AssessmentId,
                                x.Name,
                                x.Description,
                                x.Status,
                                x.UpdatedAtUtc ??
                                    x.CreatedAtUtc))
                    .ToListAsync(
                        cancellationToken));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Work.View)
        )
        {
            var workItems =
                db.Set<AssessmentWorkItem>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !x.IsArchived &&
                            (
                                !assessmentId.HasValue ||
                                x.AssessmentId ==
                                    assessmentId
                            ));

            results.AddRange(
                await workItems
                    .Where(
                        x =>
                            x.Title
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            x.WorkItemKey
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            (
                                x.Description != null &&
                                x.Description
                                    .ToLower()
                                    .Contains(
                                        normalizedLower)
                            ))
                    .OrderBy(x => x.Title)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "WorkItem",
                                x.Id,
                                x.AssessmentId,
                                x.Title,
                                x.WorkItemKey,
                                x.Status,
                                x.DueAtUtc))
                    .ToListAsync(
                        cancellationToken));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Calendar.View)
        )
        {
            var calendarItems =
                db.Set<ComplianceCalendarItem>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !x.IsArchived &&
                            (
                                !assessmentId.HasValue ||
                                x.AssessmentId ==
                                    assessmentId
                            ));

            results.AddRange(
                await calendarItems
                    .Where(
                        x =>
                            x.Title
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            (
                                x.Description != null &&
                                x.Description
                                    .ToLower()
                                    .Contains(
                                        normalizedLower)
                            ))
                    .OrderBy(x => x.Title)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "CalendarItem",
                                x.Id,
                                x.AssessmentId,
                                x.Title,
                                x.Description,
                                x.Status,
                                x.DueAtUtc ??
                                    x.StartAtUtc))
                    .ToListAsync(
                        cancellationToken));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Finding.View)
        )
        {
            var findings =
                db.Set<AssessmentFinding>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !x.IsArchived &&
                            (
                                !assessmentId.HasValue ||
                                x.AssessmentId ==
                                    assessmentId.Value
                            ));

            results.AddRange(
                await findings
                    .Where(
                        x =>
                            x.ReferenceCode
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            x.Title
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            x.Statement
                                .ToLower()
                                .Contains(
                                    normalizedLower))
                    .OrderBy(x => x.ReferenceCode)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "Finding",
                                x.Id,
                                x.AssessmentId,
                                x.Title,
                                x.ReferenceCode,
                                x.LifecycleState,
                                x.UpdatedAtUtc ??
                                    x.CreatedAtUtc))
                    .ToListAsync(
                        cancellationToken));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Poam.View)
        )
        {
            var poamQuery =
                from item
                    in db.Set<AssessmentPoamItem>()
                        .AsNoTracking()
                join plan
                    in db.Set<AssessmentPoamPlan>()
                        .AsNoTracking()
                    on item.PlanId
                    equals plan.Id
                where
                    !item.IsArchived &&
                    (
                        !assessmentId.HasValue ||
                        plan.AssessmentId ==
                            assessmentId.Value
                    )
                select new
                {
                    Item = item,
                    plan.AssessmentId
                };

            results.AddRange(
                await poamQuery
                    .Where(
                        x =>
                            x.Item.Title
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            x.Item.Deficiency
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            x.Item.RemediationPlan
                                .ToLower()
                                .Contains(
                                    normalizedLower))
                    .OrderBy(x => x.Item.Title)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "PoamItem",
                                x.Item.Id,
                                x.AssessmentId,
                                x.Item.Title,
                                x.Item.ResponsibleParty,
                                x.Item.Status,
                                x.Item
                                    .TargetCompletionDateUtc))
                    .ToListAsync(
                        cancellationToken));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Document.View)
        )
        {
            var documents =
                db.Set<ManagedDocument>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !x.IsArchived &&
                            (
                                !assessmentId.HasValue ||
                                x.AssessmentId ==
                                    assessmentId
                            ));

            results.AddRange(
                await documents
                    .Where(
                        x =>
                            x.Title
                                .ToLower()
                                .Contains(
                                    normalizedLower))
                    .OrderBy(x => x.Title)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "ManagedDocument",
                                x.Id,
                                x.AssessmentId,
                                x.Title,
                                null,
                                x.WorkflowState,
                                x.UpdatedAtUtc ??
                                    x.CreatedAtUtc))
                    .ToListAsync(
                        cancellationToken));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Assurance.View)
        )
        {
            var reviews =
                db.Set<AssessmentAssuranceReview>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !assessmentId.HasValue ||
                            x.AssessmentId ==
                                assessmentId.Value);

            results.AddRange(
                await reviews
                    .Where(
                        x =>
                            x.ReviewKey
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            x.Title
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            (
                                x.Notes != null &&
                                x.Notes
                                    .ToLower()
                                    .Contains(
                                        normalizedLower)
                            ))
                    .OrderBy(x => x.Title)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "AssuranceReview",
                                x.Id,
                                x.AssessmentId,
                                x.Title,
                                x.ReviewKey,
                                x.Status,
                                x.CompletedAtUtc ??
                                    x.OpenedAtUtc))
                    .ToListAsync(
                        cancellationToken));

            var observations =
                db.Set<
                        AssessmentAssuranceObservation>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !assessmentId.HasValue ||
                            x.AssessmentId ==
                                assessmentId.Value);

            results.AddRange(
                await observations
                    .Where(
                        x =>
                            x.ReferenceCode
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            x.Title
                                .ToLower()
                                .Contains(
                                    normalizedLower) ||
                            x.Body
                                .ToLower()
                                .Contains(
                                    normalizedLower))
                    .OrderBy(x => x.ReferenceCode)
                    .Take(boundedTake)
                    .Select(
                        x =>
                            new Step180SearchItemResult(
                                "AssuranceObservation",
                                x.Id,
                                x.AssessmentId,
                                x.Title,
                                x.ReferenceCode,
                                x.Status,
                                x.CreatedAtUtc))
                    .ToListAsync(
                        cancellationToken));
        }

        var finalResults =
            results
                .OrderByDescending(
                    x => x.RelevantAtUtc)
                .ThenBy(
                    x => x.Title,
                    StringComparer.OrdinalIgnoreCase)
                .Take(boundedTake)
                .ToArray();

        return new Step180SearchResult(
            normalizedQuery,
            finalResults.Length,
            finalResults);
    }

    public async Task<
        IReadOnlyList<AssessmentPortfolioRow>>
        ListAssessmentPortfolioAsync(
            TenantDbContext db,
            Guid organizationId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId: null,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Report.View);

        RequirePermission(
            current,
            ArtyPermissions.Assessment.View);

        return await db.Assessments
            .AsNoTracking()
            .OrderByDescending(x => x.AssessmentDate)
            .ThenBy(x => x.Name)
            .Select(
                x =>
                    new AssessmentPortfolioRow(
                        x.Id,
                        x.Name,
                        x.Status,
                        x.Framework,
                        x.AssessmentDate,
                        x.ProgressPercent,
                        x.ReadinessPercent,
                        x.IsFinalized))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<
        AssessmentOperationalReportResult>
        GetAssessmentOperationalReportAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Report.View);

        RequirePermission(
            current,
            ArtyPermissions.Assessment.View);

        var workspace =
            await _execution.GetWorkspaceAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        var now =
            DateTime.UtcNow;

        var horizon =
            now.Add(
                NotificationHorizon);

        var artifactCount =
            await db.Set<Artifact>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsDeleted && !x.IsArchived,
                    cancellationToken);

        var finalizedEvidenceCount =
            await db.Set<Artifact>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsDeleted && !x.IsArchived &&
                        x.CurrentFinalizedVersionId
                            .HasValue,
                    cancellationToken);

        var workItemCount =
            await db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived,
                    cancellationToken);

        var openWorkItemCount =
            await db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived &&
                        !x.CompletedAtUtc.HasValue,
                    cancellationToken);

        var overdueWorkItemCount =
            await db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived &&
                        !x.CompletedAtUtc.HasValue &&
                        x.DueAtUtc.HasValue &&
                        x.DueAtUtc.Value < now,
                    cancellationToken);

        var activeFindingCount =
            await db.Set<AssessmentFinding>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived &&
                        !x.ClosedAtUtc.HasValue,
                    cancellationToken);

        var poamItems =
            from item
                in db.Set<AssessmentPoamItem>()
                    .AsNoTracking()
            join plan
                in db.Set<AssessmentPoamPlan>()
                    .AsNoTracking()
                on item.PlanId
                equals plan.Id
            where
                plan.AssessmentId ==
                    assessmentId &&
                !item.IsArchived
            select item;

        var poamItemCount =
            await poamItems.CountAsync(
                cancellationToken);

        var openPoamItemCount =
            await poamItems.CountAsync(
                x =>
                    !x.ActualCompletionDateUtc
                        .HasValue,
                cancellationToken);

        var overduePoamItemCount =
            await poamItems.CountAsync(
                x =>
                    !x.ActualCompletionDateUtc
                        .HasValue &&
                    x.TargetCompletionDateUtc
                        .HasValue &&
                    x.TargetCompletionDateUtc.Value <
                        now,
                cancellationToken);

        var managedDocumentCount =
            await db.Set<ManagedDocument>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived,
                    cancellationToken);

        var finalizedManagedDocumentCount =
            await db.Set<ManagedDocument>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived &&
                        x.IsFinalized,
                    cancellationToken);

        var hasSystemSecurityPlan =
            await db.Set<
                    AssessmentSystemSecurityPlan>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken);

        var assuranceReviewCount =
            await db.Set<
                    AssessmentAssuranceReview>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken);

        var openAssuranceObservationCount =
            await db.Set<
                    AssessmentAssuranceObservation>()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        (
                            x.Status == "Open" ||
                            x.Status ==
                                "Acknowledged"
                        ),
                    cancellationToken);

        var calendarItems =
            db.Set<ComplianceCalendarItem>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived);

        var calendarItemCount =
            await calendarItems.CountAsync(
                cancellationToken);

        var overdueCalendarItemCount =
            await calendarItems.CountAsync(
                x =>
                    !x.CompletedAtUtc.HasValue &&
                    !x.CancelledAtUtc.HasValue &&
                    x.DueAtUtc.HasValue &&
                    x.DueAtUtc.Value < now,
                cancellationToken);

        var dueSoonCalendarItemCount =
            await calendarItems.CountAsync(
                x =>
                    !x.CompletedAtUtc.HasValue &&
                    !x.CancelledAtUtc.HasValue &&
                    x.DueAtUtc.HasValue &&
                    x.DueAtUtc.Value >= now &&
                    x.DueAtUtc.Value <= horizon,
                cancellationToken);

        return
            new AssessmentOperationalReportResult(
                workspace.AssessmentId,
                workspace.AssessmentName,
                workspace.Framework,
                workspace.Level,
                workspace.Revision,
                workspace.AssessmentType,
                workspace.Status,
                workspace.Outcome,
                workspace.ProgressPercent,
                workspace.ReadinessPercent,
                workspace.CurrentScore,
                workspace.MaximumScore,
                workspace.ScoringComplete,
                workspace.IsFinalized,
                workspace.Nodes.Count,
                artifactCount,
                finalizedEvidenceCount,
                workItemCount,
                openWorkItemCount,
                overdueWorkItemCount,
                activeFindingCount,
                poamItemCount,
                openPoamItemCount,
                overduePoamItemCount,
                managedDocumentCount,
                finalizedManagedDocumentCount,
                hasSystemSecurityPlan,
                assuranceReviewCount,
                openAssuranceObservationCount,
                calendarItemCount,
                overdueCalendarItemCount,
                dueSoonCalendarItemCount,
                now);
    }

    public async Task<Step180ReportExportResult>
        ExportAssessmentOperationalReportAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Report.Export);

        RequirePermission(
            current,
            ArtyPermissions.Assessment.View);

        var report =
            await GetAssessmentOperationalReportAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        var rows =
            OperationalReportRows(report);

        var builder =
            new StringBuilder();

        builder.AppendLine(
            "metric,value");

        foreach (var row in rows)
        {
            builder.Append(
                Step180Rules.CsvEscape(
                    row.Key));

            builder.Append(',');

            builder.AppendLine(
                Step180Rules.CsvEscape(
                    row.Value));
        }

        var content =
            Encoding.UTF8.GetBytes(
                builder.ToString());

        var hash =
            Step180Rules.Sha256Hex(
                content);

        var generatedAt =
            DateTime.UtcNow;

        var fileName =
            $"assessment-{assessmentId:N}-operations-{generatedAt:yyyyMMddHHmmss}.csv";

        var parametersJson =
            Step180Rules.CanonicalizeJson(
                JsonSerializer.Serialize(
                    new
                    {
                        assessmentId
                    }));

        var ledger =
            new TenantReportExport
            {
                TargetOrganizationId =
                    organizationId,

                AssessmentId =
                    assessmentId,

                ReportKey =
                    "assessment.operations",

                Format =
                    "csv",

                ParametersJson =
                    parametersJson,

                RowCount =
                    rows.Count,

                ContentSha256 =
                    hash,

                FileName =
                    fileName,

                MediaType =
                    "text/csv",

                GeneratedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?
                        .ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                GeneratedAtUtc =
                    generatedAt
            };

        db.Set<TenantReportExport>()
            .Add(ledger);

        await SaveAsync(
            db,
            cancellationToken);

        return
            new Step180ReportExportResult(
                ledger.Id,
                fileName,
                ledger.MediaType,
                hash,
                content);
    }

    public async Task<
        IReadOnlyList<Step180NotificationResult>>
        ReconcileNotificationsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Notification.Manage);

        var now =
            DateTime.UtcNow;

        var horizon =
            now.Add(
                NotificationHorizon);

        var candidates =
            new List<DeadlineCandidate>();

        if (
            current.HasPermission(
                ArtyPermissions.Work.View)
        )
        {
            var work =
                await db.Set<AssessmentWorkItem>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !x.IsArchived &&
                            !x.CompletedAtUtc.HasValue &&
                            x.OwnerUserId ==
                                current.UserId &&
                            x.DueAtUtc.HasValue &&
                            x.DueAtUtc.Value <=
                                horizon &&
                            (
                                !assessmentId.HasValue ||
                                x.AssessmentId ==
                                    assessmentId
                            ))
                    .Select(
                        x =>
                            new
                            {
                                x.Id,
                                x.AssessmentId,
                                x.WorkItemKey,
                                x.Title,
                                DueAtUtc =
                                    x.DueAtUtc!.Value
                            })
                    .ToListAsync(
                        cancellationToken);

            candidates.AddRange(
                work.Select(
                    x =>
                        DeadlineCandidate.Create(
                            "WorkItem",
                            x.Id,
                            x.AssessmentId,
                            x.WorkItemKey,
                            x.Title,
                            x.DueAtUtc,
                            now)));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Calendar.View)
        )
        {
            var calendar =
                await db
                    .Set<ComplianceCalendarItem>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            !x.IsArchived &&
                            !x.CompletedAtUtc.HasValue &&
                            !x.CancelledAtUtc.HasValue &&
                            x.OwnerUserId ==
                                current.UserId &&
                            x.DueAtUtc.HasValue &&
                            x.DueAtUtc.Value <=
                                horizon &&
                            (
                                !assessmentId.HasValue ||
                                x.AssessmentId ==
                                    assessmentId
                            ))
                    .Select(
                        x =>
                            new
                            {
                                x.Id,
                                x.AssessmentId,
                                x.SourceStableKey,
                                x.Title,
                                DueAtUtc =
                                    x.DueAtUtc!.Value
                            })
                    .ToListAsync(
                        cancellationToken);

            candidates.AddRange(
                calendar.Select(
                    x =>
                        DeadlineCandidate.Create(
                            "CalendarItem",
                            x.Id,
                            x.AssessmentId,
                            x.SourceStableKey,
                            x.Title,
                            x.DueAtUtc,
                            now)));
        }

        if (
            current.HasPermission(
                ArtyPermissions.Poam.View)
        )
        {
            var poam =
                await (
                    from item
                        in db.Set<
                                AssessmentPoamItem>()
                            .AsNoTracking()
                    join plan
                        in db.Set<
                                AssessmentPoamPlan>()
                            .AsNoTracking()
                        on item.PlanId
                        equals plan.Id
                    where
                        !item.IsArchived &&
                        !item
                            .ActualCompletionDateUtc
                            .HasValue &&
                        item.ResponsibleUserId ==
                            current.UserId &&
                        item
                            .TargetCompletionDateUtc
                            .HasValue &&
                        item
                            .TargetCompletionDateUtc
                            .Value <= horizon &&
                        (
                            !assessmentId.HasValue ||
                            plan.AssessmentId ==
                                assessmentId.Value
                        )
                    select new
                    {
                        item.Id,
                        plan.AssessmentId,
                        item.RequirementStableKey,
                        item.Title,
                        DueAtUtc =
                            item
                                .TargetCompletionDateUtc!
                                .Value
                    })
                    .ToListAsync(
                        cancellationToken);

            candidates.AddRange(
                poam.Select(
                    x =>
                        DeadlineCandidate.Create(
                            "PoamItem",
                            x.Id,
                            x.AssessmentId,
                            x.RequirementStableKey,
                            x.Title,
                            x.DueAtUtc,
                            now)));
        }

        var existingQuery =
            db.Set<TenantNotification>()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.RecipientUserId ==
                            current.UserId);

        if (assessmentId.HasValue)
        {
            existingQuery =
                existingQuery.Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId.Value);
        }

        var existing =
            await existingQuery
                .ToListAsync(
                    cancellationToken);

        var activeKeys =
            candidates
                .Select(x => x.DedupeKey)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (var candidate in candidates)
        {
            var notification =
                existing.SingleOrDefault(
                    x =>
                        string.Equals(
                            x.DedupeKey,
                            candidate.DedupeKey,
                            StringComparison.Ordinal));

            if (notification is null)
            {
                notification =
                    new TenantNotification
                    {
                        TargetOrganizationId =
                            organizationId,

                        RecipientUserId =
                            current.UserId,

                        AssessmentId =
                            candidate.AssessmentId,

                        ScopeKey =
                            Step180Rules.ScopeKey(
                                candidate.AssessmentId),

                        KindKey =
                            "Deadline",

                        SeverityKey =
                            candidate.SeverityKey,

                        Title =
                            candidate.Title,

                        Body =
                            candidate.Body,

                        SourceType =
                            candidate.SourceType,

                        SourceId =
                            candidate.SourceId,

                        SourceStableKey =
                            candidate.SourceStableKey,

                        DedupeKey =
                            candidate.DedupeKey,

                        AvailableAtUtc =
                            now,

                        ActorOrganizationId =
                            current.ActorOrganizationId,

                        AccessPath =
                            current.AccessPath
                                .ToString(),

                        Designation =
                            current.Designation?
                                .ToString(),

                        AccessGrantId =
                            current.AccessGrantId,

                        CreatedAtUtc =
                            now,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    };

                db.Set<TenantNotification>()
                    .Add(notification);

                existing.Add(
                    notification);

                continue;
            }

            /*
             * User dismissal is authoritative for
             * this delivery record. Reconciliation
             * updates source metadata but does not
             * force it back into the user's inbox.
             */
            notification.AssessmentId =
                candidate.AssessmentId;

            notification.ScopeKey =
                Step180Rules.ScopeKey(
                    candidate.AssessmentId);

            notification.SeverityKey =
                candidate.SeverityKey;

            notification.Title =
                candidate.Title;

            notification.Body =
                candidate.Body;

            notification.SourceStableKey =
                candidate.SourceStableKey;

            notification.WithdrawnAtUtc =
                null;

            notification.UpdatedAtUtc =
                now;

            notification.ConcurrencyToken =
                Guid.NewGuid();
        }

        foreach (
            var notification
            in existing.Where(
                x =>
                    !activeKeys.Contains(
                        x.DedupeKey) &&
                    !x.DismissedAtUtc.HasValue &&
                    !x.WithdrawnAtUtc.HasValue)
        )
        {
            notification.WithdrawnAtUtc =
                now;

            notification.UpdatedAtUtc =
                now;

            notification.ConcurrencyToken =
                Guid.NewGuid();
        }

        await SaveAsync(
            db,
            cancellationToken);

        return await ListNotificationsCoreAsync(
            db,
            current,
            organizationId,
            assessmentId,
            includeDismissed: false,
            cancellationToken);
    }

    public async Task<
        IReadOnlyList<Step180NotificationResult>>
        ListNotificationsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            bool includeDismissed,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Notification.View);

        return await ListNotificationsCoreAsync(
            db,
            current,
            organizationId,
            assessmentId,
            includeDismissed,
            cancellationToken);
    }

    public Task<Step180NotificationResult>
        MarkNotificationReadAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            Guid notificationId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken =
                default) =>
            ChangeNotificationStateAsync(
                db,
                organizationId,
                assessmentId,
                notificationId,
                expectedConcurrencyToken,
                NotificationMutation.Read,
                cancellationToken);

    public Task<Step180NotificationResult>
        MarkNotificationUnreadAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            Guid notificationId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken =
                default) =>
            ChangeNotificationStateAsync(
                db,
                organizationId,
                assessmentId,
                notificationId,
                expectedConcurrencyToken,
                NotificationMutation.Unread,
                cancellationToken);

    public Task<Step180NotificationResult>
        DismissNotificationAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            Guid notificationId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken =
                default) =>
            ChangeNotificationStateAsync(
                db,
                organizationId,
                assessmentId,
                notificationId,
                expectedConcurrencyToken,
                NotificationMutation.Dismiss,
                cancellationToken);

    public async Task<
        IReadOnlyList<Step180SavedViewResult>>
        ListSavedViewsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            string? moduleKey,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.View);

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        var query =
            db.Set<TenantSavedView>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            current.UserId &&
                        x.ScopeKey ==
                            scopeKey);

        if (
            !string.IsNullOrWhiteSpace(
                moduleKey)
        )
        {
            var normalizedModule =
                Rule(
                    () =>
                        Step180Rules.RequireText(
                            moduleKey,
                            "Module key",
                            100));

            query =
                query.Where(
                    x =>
                        x.ModuleKey ==
                            normalizedModule);
        }

        return await query
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.ModuleKey)
            .ThenBy(x => x.Name)
            .Select(x => SavedViewResult(x))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<Step180SavedViewResult>
        CreateSavedViewAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            CreateStep180SavedViewRequest request,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.Manage);

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        var moduleKey =
            Rule(
                () =>
                    Step180Rules.RequireText(
                        request.ModuleKey,
                        "Module key",
                        100));

        var name =
            Rule(
                () =>
                    Step180Rules.RequireText(
                        request.Name,
                        "Saved view name",
                        200));

        var filterJson =
            Rule(
                () =>
                    Step180Rules
                        .CanonicalizeJson(
                            request.FilterJson));

        var sortJson =
            Rule(
                () =>
                    Step180Rules
                        .OptionalCanonicalizeJson(
                            request.SortJson));

        var duplicate =
            await db.Set<TenantSavedView>()
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            current.UserId &&
                        x.ScopeKey ==
                            scopeKey &&
                        x.ModuleKey ==
                            moduleKey &&
                        x.Name ==
                            name,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "productivity.saved_view.duplicate",
                "A saved view with this name already exists in the selected module and scope.");
        }

        if (request.IsDefault)
        {
            await ClearDefaultSavedViewsAsync(
                db,
                organizationId,
                current.UserId,
                scopeKey,
                moduleKey,
                exceptId: null,
                cancellationToken);
        }

        var value =
            new TenantSavedView
            {
                TargetOrganizationId =
                    organizationId,

                UserId =
                    current.UserId,

                AssessmentId =
                    assessmentId,

                ScopeKey =
                    scopeKey,

                ModuleKey =
                    moduleKey,

                Name =
                    name,

                FilterJson =
                    filterJson,

                SortJson =
                    sortJson,

                IsDefault =
                    request.IsDefault,

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<TenantSavedView>()
            .Add(value);

        await SaveAsync(
            db,
            cancellationToken);

        return SavedViewResult(value);
    }

    public async Task<Step180SavedViewResult>
        UpdateSavedViewAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            Guid savedViewId,
            UpdateStep180SavedViewRequest request,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.Manage);

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        var value =
            await db.Set<TenantSavedView>()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            savedViewId &&
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            current.UserId &&
                        x.ScopeKey ==
                            scopeKey,
                    cancellationToken)
                ?? throw NotFound(
                    "productivity.saved_view.not_found",
                    "Saved view was not found.");

        RequireConcurrency(
            value.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        var moduleKey =
            Rule(
                () =>
                    Step180Rules.RequireText(
                        request.ModuleKey,
                        "Module key",
                        100));

        var name =
            Rule(
                () =>
                    Step180Rules.RequireText(
                        request.Name,
                        "Saved view name",
                        200));

        var duplicate =
            await db.Set<TenantSavedView>()
                .AnyAsync(
                    x =>
                        x.Id !=
                            savedViewId &&
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            current.UserId &&
                        x.ScopeKey ==
                            scopeKey &&
                        x.ModuleKey ==
                            moduleKey &&
                        x.Name ==
                            name,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "productivity.saved_view.duplicate",
                "A saved view with this name already exists in the selected module and scope.");
        }

        if (request.IsDefault)
        {
            await ClearDefaultSavedViewsAsync(
                db,
                organizationId,
                current.UserId,
                scopeKey,
                moduleKey,
                savedViewId,
                cancellationToken);
        }

        value.ModuleKey =
            moduleKey;

        value.Name =
            name;

        value.FilterJson =
            Rule(
                () =>
                    Step180Rules
                        .CanonicalizeJson(
                            request.FilterJson));

        value.SortJson =
            Rule(
                () =>
                    Step180Rules
                        .OptionalCanonicalizeJson(
                            request.SortJson));

        value.IsDefault =
            request.IsDefault;

        value.UpdatedAtUtc =
            DateTime.UtcNow;

        value.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            db,
            cancellationToken);

        return SavedViewResult(value);
    }

    public async Task DeleteSavedViewAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid? assessmentId,
        Guid savedViewId,
        Guid expectedConcurrencyToken,
        CancellationToken cancellationToken =
            default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.Manage);

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        var value =
            await db.Set<TenantSavedView>()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            savedViewId &&
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            current.UserId &&
                        x.ScopeKey ==
                            scopeKey,
                    cancellationToken)
                ?? throw NotFound(
                    "productivity.saved_view.not_found",
                    "Saved view was not found.");

        RequireConcurrency(
            value.ConcurrencyToken,
            expectedConcurrencyToken);

        db.Remove(value);

        await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task<
        IReadOnlyList<Step180PinnedItemResult>>
        ListPinnedItemsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.View);

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        return await db.Set<TenantPinnedItem>()
            .AsNoTracking()
            .Where(
                x =>
                    x.TargetOrganizationId ==
                        organizationId &&
                    x.UserId ==
                        current.UserId &&
                    x.ScopeKey ==
                        scopeKey)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => PinnedResult(x))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<Step180PinnedItemResult>
        PinItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            CreateStep180PinnedItemRequest request,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.Manage);

        if (request.ItemId == Guid.Empty)
        {
            throw BadRequest(
                "productivity.pin.item_id_required",
                "Pinned item ID is required.");
        }

        var itemType =
            Rule(
                () =>
                    Step180Rules
                        .NormalizeItemType(
                            request.ItemType));

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        var referenceKey =
            ReferenceKey(
                itemType,
                request.ItemId,
                request.ItemVersionId);

        var existing =
            await db.Set<TenantPinnedItem>()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            current.UserId &&
                        x.ScopeKey ==
                            scopeKey &&
                        x.ReferenceKey ==
                            referenceKey,
                    cancellationToken);

        if (existing is not null)
        {
            existing.DisplayLabelSnapshot =
                Rule(
                    () =>
                        Step180Rules.OptionalText(
                            request
                                .DisplayLabelSnapshot,
                            500));

            existing.UpdatedAtUtc =
                DateTime.UtcNow;

            existing.ConcurrencyToken =
                Guid.NewGuid();

            await SaveAsync(
                db,
                cancellationToken);

            return PinnedResult(existing);
        }

        var value =
            new TenantPinnedItem
            {
                TargetOrganizationId =
                    organizationId,

                UserId =
                    current.UserId,

                AssessmentId =
                    assessmentId,

                ScopeKey =
                    scopeKey,

                ReferenceKey =
                    referenceKey,

                ItemType =
                    itemType,

                ItemId =
                    request.ItemId,

                ItemVersionId =
                    request.ItemVersionId,

                DisplayLabelSnapshot =
                    Rule(
                        () =>
                            Step180Rules.OptionalText(
                                request
                                    .DisplayLabelSnapshot,
                                500)),

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<TenantPinnedItem>()
            .Add(value);

        await SaveAsync(
            db,
            cancellationToken);

        return PinnedResult(value);
    }

    public async Task UnpinItemAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid? assessmentId,
        Guid pinnedItemId,
        Guid expectedConcurrencyToken,
        CancellationToken cancellationToken =
            default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.Manage);

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        var value =
            await db.Set<TenantPinnedItem>()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            pinnedItemId &&
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            current.UserId &&
                        x.ScopeKey ==
                            scopeKey,
                    cancellationToken)
                ?? throw NotFound(
                    "productivity.pin.not_found",
                    "Pinned item was not found.");

        RequireConcurrency(
            value.ConcurrencyToken,
            expectedConcurrencyToken);

        db.Remove(value);

        await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task<
        IReadOnlyList<Step180RecentItemResult>>
        ListRecentItemsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            int take,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.View);

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        var boundedTake =
            Step180Rules.BoundedTake(
                take,
                Step180Rules.MaximumRecentTake);

        return await db.Set<TenantRecentItem>()
            .AsNoTracking()
            .Where(
                x =>
                    x.TargetOrganizationId ==
                        organizationId &&
                    x.UserId ==
                        current.UserId &&
                    x.ScopeKey ==
                        scopeKey)
            .OrderByDescending(
                x => x.LastAccessedAtUtc)
            .Take(boundedTake)
            .Select(x => RecentResult(x))
            .ToListAsync(
                cancellationToken);
    }

    public async Task<Step180RecentItemResult>
        TouchRecentItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            TouchStep180RecentItemRequest request,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Productivity.Manage);

        if (request.ItemId == Guid.Empty)
        {
            throw BadRequest(
                "productivity.recent.item_id_required",
                "Recent item ID is required.");
        }

        var itemType =
            Rule(
                () =>
                    Step180Rules
                        .NormalizeItemType(
                            request.ItemType));

        var scopeKey =
            Step180Rules.ScopeKey(
                assessmentId);

        var referenceKey =
            ReferenceKey(
                itemType,
                request.ItemId,
                request.ItemVersionId);

        var now =
            DateTime.UtcNow;

        var value =
            await db.Set<TenantRecentItem>()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            current.UserId &&
                        x.ScopeKey ==
                            scopeKey &&
                        x.ReferenceKey ==
                            referenceKey,
                    cancellationToken);

        if (value is null)
        {
            value =
                new TenantRecentItem
                {
                    TargetOrganizationId =
                        organizationId,

                    UserId =
                        current.UserId,

                    AssessmentId =
                        assessmentId,

                    ScopeKey =
                        scopeKey,

                    ReferenceKey =
                        referenceKey,

                    ItemType =
                        itemType,

                    ItemId =
                        request.ItemId,

                    ItemVersionId =
                        request.ItemVersionId,

                    DisplayLabelSnapshot =
                        Rule(
                            () =>
                                Step180Rules
                                    .OptionalText(
                                        request
                                            .DisplayLabelSnapshot,
                                        500)),

                    LastAccessedAtUtc =
                        now,

                    AccessCount =
                        1,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            db.Set<TenantRecentItem>()
                .Add(value);
        }
        else
        {
            value.DisplayLabelSnapshot =
                Rule(
                    () =>
                        Step180Rules.OptionalText(
                            request
                                .DisplayLabelSnapshot,
                            500));

            value.LastAccessedAtUtc =
                now;

            checked
            {
                value.AccessCount++;
            }

            value.ConcurrencyToken =
                Guid.NewGuid();
        }

        await SaveAsync(
            db,
            cancellationToken);

        return RecentResult(value);
    }

    private async Task<Step180NotificationResult>
        ChangeNotificationStateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            Guid notificationId,
            Guid expectedConcurrencyToken,
            NotificationMutation mutation,
            CancellationToken cancellationToken)
    {
        var current =
            await RequireScopeAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Notification.Manage);

        var notification =
            await db.Set<TenantNotification>()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            notificationId &&
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.RecipientUserId ==
                            current.UserId &&
                        (
                            !assessmentId.HasValue ||
                            x.AssessmentId ==
                                assessmentId.Value
                        ),
                    cancellationToken)
                ?? throw NotFound(
                    "notification.not_found",
                    "Notification was not found.");

        RequireConcurrency(
            notification.ConcurrencyToken,
            expectedConcurrencyToken);

        var now =
            DateTime.UtcNow;

        switch (mutation)
        {
            case NotificationMutation.Read:
                notification.ReadAtUtc =
                    now;
                break;

            case NotificationMutation.Unread:
                notification.ReadAtUtc =
                    null;
                break;

            case NotificationMutation.Dismiss:
                notification.DismissedAtUtc =
                    now;
                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported notification mutation.");
        }

        notification.UpdatedAtUtc =
            now;

        notification.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            db,
            cancellationToken);

        return NotificationResult(
            notification);
    }

    private static async Task<
        IReadOnlyList<Step180NotificationResult>>
        ListNotificationsCoreAsync(
            TenantDbContext db,
            ActiveSecurityContext current,
            Guid organizationId,
            Guid? assessmentId,
            bool includeDismissed,
            CancellationToken cancellationToken)
    {
        var query =
            db.Set<TenantNotification>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.RecipientUserId ==
                            current.UserId);

        if (assessmentId.HasValue)
        {
            query =
                query.Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId.Value);
        }

        if (!includeDismissed)
        {
            query =
                query.Where(
                    x =>
                        !x.DismissedAtUtc.HasValue &&
                        !x.WithdrawnAtUtc.HasValue);
        }

        return await query
            .OrderBy(x => x.ReadAtUtc.HasValue)
            .ThenByDescending(x => x.AvailableAtUtc)
            .Select(x => NotificationResult(x))
            .ToListAsync(
                cancellationToken);
    }

    private async Task<ActiveSecurityContext>
        RequireScopeAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            throw new Step180TenantException(
                401,
                "security_context.required",
                "An active security context is required.");
        }

        if (
            current.TargetOrganizationId !=
                organizationId
        )
        {
            throw NotFound(
                "security_context.target_mismatch",
                "The requested organization was not found in the active security context.");
        }

        if (current.AssessmentId.HasValue)
        {
            if (
                !assessmentId.HasValue ||
                assessmentId.Value !=
                    current.AssessmentId.Value
            )
            {
                throw NotFound(
                    "security_context.assessment_scope_mismatch",
                    "The requested scope was not found in the active security context.");
            }
        }

        if (assessmentId.HasValue)
        {
            RequirePermission(
                current,
                ArtyPermissions.Assessment.View);

            var exists =
                await db.Assessments
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                assessmentId.Value,
                        cancellationToken);

            if (!exists)
            {
                throw NotFound(
                    "assessment.not_found",
                    "Assessment was not found.");
            }
        }

        return current;
    }

    private static void RequirePermission(
        ActiveSecurityContext current,
        string permission)
    {
        if (!current.HasPermission(permission))
        {
            throw new Step180TenantException(
                403,
                "permission.denied",
                $"Permission '{permission}' is required.");
        }
    }

    private static async Task
        ClearDefaultSavedViewsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid userId,
            string scopeKey,
            string moduleKey,
            Guid? exceptId,
            CancellationToken cancellationToken)
    {
        var defaults =
            await db.Set<TenantSavedView>()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.UserId ==
                            userId &&
                        x.ScopeKey ==
                            scopeKey &&
                        x.ModuleKey ==
                            moduleKey &&
                        x.IsDefault &&
                        (
                            !exceptId.HasValue ||
                            x.Id !=
                                exceptId.Value
                        ))
                .ToListAsync(
                    cancellationToken);

        foreach (var value in defaults)
        {
            value.IsDefault =
                false;

            value.UpdatedAtUtc =
                DateTime.UtcNow;

            value.ConcurrencyToken =
                Guid.NewGuid();
        }
    }

    private static IReadOnlyList<
        KeyValuePair<string, string>>
        OperationalReportRows(
            AssessmentOperationalReportResult report)
    {
        static string Value<T>(
            T value) =>
            Convert.ToString(
                value,
                CultureInfo.InvariantCulture) ??
            string.Empty;

        return
            new[]
            {
                Pair(
                    "assessment_id",
                    report.AssessmentId.ToString()),

                Pair(
                    "assessment_name",
                    report.AssessmentName),

                Pair(
                    "framework",
                    report.Framework),

                Pair(
                    "level",
                    report.Level),

                Pair(
                    "revision",
                    report.Revision),

                Pair(
                    "assessment_type",
                    report.AssessmentType),

                Pair(
                    "status",
                    report.Status),

                Pair(
                    "outcome",
                    report.Outcome),

                Pair(
                    "progress_percent",
                    Value(
                        report.ProgressPercent)),

                Pair(
                    "readiness_percent",
                    Value(
                        report.ReadinessPercent)),

                Pair(
                    "current_score",
                    Value(
                        report.CurrentScore)),

                Pair(
                    "maximum_score",
                    Value(
                        report.MaximumScore)),

                Pair(
                    "scoring_complete",
                    Value(
                        report.ScoringComplete)),

                Pair(
                    "is_finalized",
                    Value(
                        report.IsFinalized)),

                Pair(
                    "requirement_node_count",
                    Value(
                        report.RequirementNodeCount)),

                Pair(
                    "artifact_count",
                    Value(
                        report.ArtifactCount)),

                Pair(
                    "finalized_evidence_count",
                    Value(
                        report.FinalizedEvidenceCount)),

                Pair(
                    "work_item_count",
                    Value(
                        report.WorkItemCount)),

                Pair(
                    "open_work_item_count",
                    Value(
                        report.OpenWorkItemCount)),

                Pair(
                    "overdue_work_item_count",
                    Value(
                        report.OverdueWorkItemCount)),

                Pair(
                    "active_finding_count",
                    Value(
                        report.ActiveFindingCount)),

                Pair(
                    "poam_item_count",
                    Value(
                        report.PoamItemCount)),

                Pair(
                    "open_poam_item_count",
                    Value(
                        report.OpenPoamItemCount)),

                Pair(
                    "overdue_poam_item_count",
                    Value(
                        report.OverduePoamItemCount)),

                Pair(
                    "managed_document_count",
                    Value(
                        report.ManagedDocumentCount)),

                Pair(
                    "finalized_managed_document_count",
                    Value(
                        report.FinalizedManagedDocumentCount)),

                Pair(
                    "has_system_security_plan",
                    Value(
                        report.HasSystemSecurityPlan)),

                Pair(
                    "assurance_review_count",
                    Value(
                        report.AssuranceReviewCount)),

                Pair(
                    "open_assurance_observation_count",
                    Value(
                        report
                            .OpenAssuranceObservationCount)),

                Pair(
                    "calendar_item_count",
                    Value(
                        report.CalendarItemCount)),

                Pair(
                    "overdue_calendar_item_count",
                    Value(
                        report
                            .OverdueCalendarItemCount)),

                Pair(
                    "due_soon_calendar_item_count",
                    Value(
                        report
                            .DueSoonCalendarItemCount)),

                Pair(
                    "generated_at_utc",
                    report.GeneratedAtUtc.ToString(
                        "O",
                        CultureInfo.InvariantCulture))
            };
    }

    private static KeyValuePair<string, string>
        Pair(
            string key,
            string? value) =>
            new(
                key,
                value ?? string.Empty);

    private static string ReferenceKey(
        string itemType,
        Guid itemId,
        Guid? itemVersionId) =>
        itemVersionId.HasValue
            ? $"{itemType}:{itemId:N}:{itemVersionId.Value:N}"
            : $"{itemType}:{itemId:N}";

    private static Step180NotificationResult
        NotificationResult(
            TenantNotification value) =>
            new(
                value.Id,
                value.AssessmentId,
                value.KindKey,
                value.SeverityKey,
                value.Title,
                value.Body,
                value.SourceType,
                value.SourceId,
                value.SourceStableKey,
                value.AvailableAtUtc,
                value.ReadAtUtc,
                value.DismissedAtUtc,
                value.WithdrawnAtUtc,
                value.ConcurrencyToken);

    private static Step180SavedViewResult
        SavedViewResult(
            TenantSavedView value) =>
            new(
                value.Id,
                value.AssessmentId,
                value.ModuleKey,
                value.Name,
                value.FilterJson,
                value.SortJson,
                value.IsDefault,
                value.ConcurrencyToken);

    private static Step180PinnedItemResult
        PinnedResult(
            TenantPinnedItem value) =>
            new(
                value.Id,
                value.AssessmentId,
                value.ItemType,
                value.ItemId,
                value.ItemVersionId,
                value.DisplayLabelSnapshot,
                value.CreatedAtUtc,
                value.ConcurrencyToken);

    private static Step180RecentItemResult
        RecentResult(
            TenantRecentItem value) =>
            new(
                value.Id,
                value.AssessmentId,
                value.ItemType,
                value.ItemId,
                value.ItemVersionId,
                value.DisplayLabelSnapshot,
                value.LastAccessedAtUtc,
                value.AccessCount,
                value.ConcurrencyToken);

    private static void RequireConcurrency(
        Guid actual,
        Guid expected)
    {
        if (
            expected == Guid.Empty ||
            actual != expected
        )
        {
            throw Conflict(
                "concurrency.conflict",
                "The record changed concurrently. Refresh and retry.");
        }
    }

    private static T Rule<T>(
        Func<T> operation)
    {
        try
        {
            return operation();
        }
        catch (ArgumentException exception)
        {
            throw BadRequest(
                "validation.failed",
                exception.Message,
                exception);
        }
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException
                exception)
        {
            throw Conflict(
                "concurrency.conflict",
                "The record changed concurrently. Refresh and retry.",
                exception);
        }
        catch (
            DbUpdateException
                exception)
        {
            throw Conflict(
                "persistence.constraint",
                "The operation violated a persistence constraint.",
                exception);
        }
    }

    private static Step180TenantException
        BadRequest(
            string code,
            string message,
            Exception? innerException = null) =>
            new(
                400,
                code,
                message,
                innerException);

    private static Step180TenantException
        NotFound(
            string code,
            string message) =>
            new(
                404,
                code,
                message);

    private static Step180TenantException
        Conflict(
            string code,
            string message,
            Exception? innerException = null) =>
            new(
                409,
                code,
                message,
                innerException);

    private enum NotificationMutation
    {
        Read,
        Unread,
        Dismiss
    }

    private sealed record DeadlineCandidate(
        string SourceType,
        Guid SourceId,
        Guid? AssessmentId,
        string? SourceStableKey,
        string Title,
        DateTime DueAtUtc,
        string SeverityKey,
        string Body,
        string DedupeKey)
    {
        public static DeadlineCandidate Create(
            string sourceType,
            Guid sourceId,
            Guid? assessmentId,
            string? sourceStableKey,
            string title,
            DateTime dueAtUtc,
            DateTime now)
        {
            var dueUtc =
                dueAtUtc.ToUniversalTime();

            var overdue =
                dueUtc < now;

            return new DeadlineCandidate(
                sourceType,
                sourceId,
                assessmentId,
                sourceStableKey,
                title,
                dueUtc,
                overdue
                    ? "Overdue"
                    : "DueSoon",
                overdue
                    ? $"Overdue since {dueUtc:O}."
                    : $"Due {dueUtc:O}.",
                $"{sourceType}:{sourceId:N}");
        }
    }
}
