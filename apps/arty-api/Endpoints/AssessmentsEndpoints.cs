using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services;
using Arty.Application.Assessments;
using Arty.Application.Frameworks;
using Arty.Application.Security;
using Arty.Contracts.Assessments;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class AssessmentsEndpoints
{
    private static readonly Regex CustomFieldKeyPattern =
        new(
            "^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static void MapAssessmentsEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments")
            .EnforceTargetOrganizationBoundary();

        group.MapGet(
            "",
            GetAssessmentsAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);

        group.MapGet(
            "/{assessmentId:guid}",
            GetAssessmentAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);

        group.MapGet(
            "/{assessmentId:guid}/history",
            GetAssessmentHistoryAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);

        group.MapPost(
            "/import-preview",
            PreviewImportAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Create);

        group.MapPost(
            "",
            CreateAssessmentAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Create);

        group.MapPut(
            "/{assessmentId:guid}",
            UpdateAssessmentAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);

        group.MapPost(
            "/{assessmentId:guid}/finalize",
            FinalizeAssessmentAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);

        group.MapPost(
            "/{assessmentId:guid}/reopen",
            ReopenAssessmentAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);
    }

    private static async Task<IResult>
        GetAssessmentsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessments =
            await tenantDb.Assessments
                .AsNoTracking()
                .OrderByDescending(
                    x => x.CreatedAtUtc)
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            assessments.Select(ToSummary));
    }

    private static async Task<IResult>
        GetAssessmentAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await LoadAssessmentAsync(
                tenantDb,
                assessmentId,
                tracking: false,
                cancellationToken);

        return assessment is null
            ? Results.NotFound()
            : Results.Ok(
                ToDetail(assessment));
    }

    private static async Task<IResult>
        GetAssessmentHistoryAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var exists =
            await tenantDb.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (!exists)
        {
            return Results.NotFound();
        }

        var revisions =
            await tenantDb.AssessmentRevisions
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId)
                .OrderByDescending(
                    x => x.VersionNumber)
                .Select(
                    x =>
                        new AssessmentRevisionResponse(
                            x.Id,
                            x.VersionNumber,
                            x.EventType,
                            x.SnapshotJson,
                            x.Reason,
                            x.ChangedByUserId,
                            x.TargetOrganizationId,
                            x.ActorOrganizationId,
                            x.AccessPath,
                            x.Designation,
                            x.AccessGrantId,
                            x.OccurredAtUtc))
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(revisions);
    }

    private static async Task<IResult>
        PreviewImportAsync(
            Guid organizationId,
            AssessmentImportPreviewRequest request,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        /*
         * Validate the active organization boundary
         * before returning request-validation details.
         */
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        if (request.SourceAssessmentId == Guid.Empty ||
            request.TargetFrameworkId == Guid.Empty ||
            request.TargetFrameworkVersionId == Guid.Empty)
        {
            return BadRequest(
                "Source assessment and target framework references are required.");
        }

        if (!AssessmentRules
                .IsKnownReconciliationMode(
                    request.ReconciliationMode))
        {
            return BadRequest(
                "A valid reconciliation mode is required.");
        }

        var targetFrameworkVersion =
            await tenantDb.FrameworkVersions
                .AsNoTracking()
                .Include(x => x.Framework)
                .SingleOrDefaultAsync(
                    x =>
                        x.FrameworkId ==
                            request.TargetFrameworkId &&
                        x.Id ==
                            request.TargetFrameworkVersionId &&
                        x.Status ==
                            FrameworkVersionStatuses
                                .Published,
                    cancellationToken);

        if (targetFrameworkVersion is null)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The target framework version is not published or does not exist in the target organization workspace."
                });
        }

        if (!CmmcAssessmentVersionRules
                .CanCreateAgainstVersion(
                    targetFrameworkVersion
                        .Framework.Layer,
                    targetFrameworkVersion.Profile,
                    targetFrameworkVersion
                        .Framework
                        .CurrentPublishedVersionId,
                    targetFrameworkVersion.Id))
        {
            return Results.Conflict(
                new
                {
                    error =
                        "New CMMC assessments must use the current authoritative framework version."
                });
        }

        var source =
            await LoadAssessmentAsync(
                tenantDb,
                request.SourceAssessmentId,
                tracking: false,
                cancellationToken);

        if (source is null)
        {
            return Results.NotFound(
                new
                {
                    error =
                        "The source assessment was not found in the active organization."
                });
        }

        var exactFrameworkMatch =
            AssessmentRules
                .FrameworkReferencesMatch(
                    source.FrameworkId,
                    source.FrameworkVersionId,
                    request.TargetFrameworkId,
                    request.TargetFrameworkVersionId);

        var warnings =
            new List<string>();

        var compatibility =
            exactFrameworkMatch
                ? "Exact"
                : "RequiresReconciliation";

        if (!exactFrameworkMatch)
        {
            warnings.Add(
                "The source and target framework versions differ. Imported configuration must be reconciled against the selected target framework version.");

            if (string.Equals(
                    request.ReconciliationMode,
                    AssessmentReconciliationModes.Copy,
                    StringComparison.Ordinal))
            {
                warnings.Add(
                    "Copy reconciliation cannot be used across different framework versions. Use Reference or Remap.");
            }
        }

        return Results.Ok(
            new AssessmentImportPreviewResponse(
                source.Id,
                source.Name,
                source.FrameworkId,
                source.FrameworkVersionId,
                request.TargetFrameworkId,
                request.TargetFrameworkVersionId,
                compatibility,
                request.ReconciliationMode,
                source.IsFinalized,
                source.TeamMembers.Count(
                    x => x.IsActive),
                source.CustomFields.Count,
                request.CopyTeam,
                request.CopyCustomFields,
                request.CopyQaOverride,
                request.CarryForwardOpenPoam,
                warnings));
    }

    private static async Task<IResult>
        CreateAssessmentAsync(
            Guid organizationId,
            CreateAssessmentRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        /*
         * Resolve the signed target organization
         * boundary before inspecting request data.
         * This prevents cross-tenant callers from
         * using validation responses as an oracle.
         */
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var validationError =
            ValidateCreateRequest(request);

        if (validationError is not null)
        {
            return BadRequest(validationError);
        }
        var selectedFrameworkVersion =
            await tenantDb.FrameworkVersions
                .AsNoTracking()
                .Include(x => x.Framework)
                .Include(x => x.Nodes)
                .Include(x => x.ScoringProfile)
                    .ThenInclude(x => x!.Rules)
                .SingleOrDefaultAsync(
                    x =>
                        x.FrameworkId ==
                            request.FrameworkId &&
                        x.Id ==
                            request.FrameworkVersionId &&
                        x.Status ==
                            FrameworkVersionStatuses
                                .Published,
                    cancellationToken);

        if (selectedFrameworkVersion is null)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The selected framework version is not published or does not exist in the target organization workspace."
                });
        }

        if (!CmmcAssessmentVersionRules
                .CanCreateAgainstVersion(
                    selectedFrameworkVersion
                        .Framework.Layer,
                    selectedFrameworkVersion.Profile,
                    selectedFrameworkVersion
                        .Framework
                        .CurrentPublishedVersionId,
                    selectedFrameworkVersion.Id))
        {
            return Results.Conflict(
                new
                {
                    error =
                        "New CMMC assessments must use the current authoritative framework version."
                });
        }
        Assessment? sourceAssessment =
            null;

        if (string.Equals(
                request.CreationMode,
                AssessmentCreationModes.PreviousAssessment,
                StringComparison.Ordinal))
        {
            sourceAssessment =
                await LoadAssessmentAsync(
                    tenantDb,
                    request.SourceAssessmentId!.Value,
                    tracking: false,
                    cancellationToken);

            if (sourceAssessment is null)
            {
                return Results.NotFound(
                    new
                    {
                        error =
                            "The source assessment was not found in the active organization."
                    });
            }

            var previousOptions =
                request.PreviousAssessment!;

            var exactFrameworkMatch =
                AssessmentRules
                    .FrameworkReferencesMatch(
                        sourceAssessment.FrameworkId,
                        sourceAssessment.FrameworkVersionId,
                        request.FrameworkId,
                        request.FrameworkVersionId);

            if (!exactFrameworkMatch &&
                string.Equals(
                    previousOptions.ReconciliationMode,
                    AssessmentReconciliationModes.Copy,
                    StringComparison.Ordinal))
            {
                return Results.Conflict(
                    new
                    {
                        error =
                            "Copy reconciliation requires the same framework and framework version. Preview the import and use Reference or Remap for a different framework version."
                    });
            }
        }

        var now =
            DateTime.UtcNow;

        var assessment =
            new Assessment
            {
                Name =
                    request.Name.Trim(),

                Description =
                    Normalize(request.Description),

                FrameworkId =
                    request.FrameworkId,

                FrameworkVersionId =
                    request.FrameworkVersionId,

                Framework =
                    selectedFrameworkVersion
                        .Framework.Name,

                Level =
                    selectedFrameworkVersion.Level ??
                    string.Empty,

                Revision =
                    selectedFrameworkVersion.Revision,

                AssessmentType =
                    request.AssessmentType.Trim(),

                Status =
                    string.IsNullOrWhiteSpace(
                        request.Status)
                        ? AssessmentStatuses.InProgress
                        : request.Status.Trim(),

                AssessmentDate =
                    request.AssessmentDate,

                RequireArtifactQaApproval =
                    request.RequireArtifactQaApproval,

                CreationMode =
                    request.CreationMode,

                SourceTemplateId =
                    request.SourceTemplateId,

                SourceTemplateVersionId =
                    request.SourceTemplateVersionId,

                SourceAssessmentId =
                    request.SourceAssessmentId,

                ProgressPercent =
                    0m,

                ReadinessPercent =
                    null,

                VersionNumber =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now
            };

        var teamError =
            ApplyInitialTeam(
                assessment,
                request.TeamMembers,
                sourceAssessment,
                request.PreviousAssessment,
                current.UserId,
                now);

        if (teamError is not null)
        {
            return BadRequest(teamError);
        }

        var customFieldError =
            ApplyInitialCustomFields(
                assessment,
                request.CustomFields,
                sourceAssessment,
                request.PreviousAssessment,
                now);

        if (customFieldError is not null)
        {
            return BadRequest(customFieldError);
        }

        if (sourceAssessment is not null)
        {
            var previous =
                request.PreviousAssessment!;

            if (previous.CopyQaOverride)
            {
                assessment.RequireArtifactQaApproval =
                    sourceAssessment
                        .RequireArtifactQaApproval;
            }

            assessment.LineageEntries.Add(
                new AssessmentLineage
                {
                    AssessmentId =
                        assessment.Id,

                    SourceAssessmentId =
                        sourceAssessment.Id,

                    SourceFrameworkId =
                        sourceAssessment.FrameworkId,

                    SourceFrameworkVersionId =
                        sourceAssessment
                            .FrameworkVersionId,

                    CreationMode =
                        AssessmentCreationModes
                            .PreviousAssessment,

                    ReconciliationMode =
                        previous.ReconciliationMode,

                    CopiedTeam =
                        previous.CopyTeam,

                    CopiedCustomFields =
                        previous.CopyCustomFields,

                    CopiedQaOverride =
                        previous.CopyQaOverride,

                    CarryForwardOpenPoam =
                        previous
                            .CarryForwardOpenPoam,

                    Notes =
                        Normalize(
                            previous.Notes),

                    CreatedByUserId =
                        current.UserId,

                    CreatedAtUtc =
                        now
                });
        }

        assessment.Revisions.Add(
            CreateRevision(
                assessment,
                current,
                AssessmentRevisionEventTypes.Created,
                reason: null,
                now));

        tenantDb.Assessments.Add(
            assessment);

        AssessmentFrameworkMaterializer.Materialize(
            assessment,
            selectedFrameworkVersion,
            assessment.CreatedAtUtc);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Created(
            $"/api/organizations/{organizationId}/assessments/{assessment.Id}",
            ToDetail(assessment));
    }

    private static async Task<IResult>
        UpdateAssessmentAsync(
            Guid organizationId,
            Guid assessmentId,
            UpdateAssessmentRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await LoadAssessmentAsync(
                tenantDb,
                assessmentId,
                tracking: true,
                cancellationToken);

        if (assessment is null)
        {
            return Results.NotFound();
        }

        if (assessment.IsFinalized)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment is finalized. Reopen it before modifying assessment configuration."
                });
        }

        if (assessment.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return ConcurrencyConflict(
                assessment);
        }

        var validationError =
            ValidateUpdateRequest(
                assessment,
                request);

        if (validationError is not null)
        {
            return BadRequest(
                validationError);
        }

        assessment.Name =
            request.Name.Trim();

        assessment.Description =
            Normalize(
                request.Description);

        assessment.AssessmentType =
            request.AssessmentType.Trim();

        var previousStatus =
            assessment.Status;

        assessment.Status =
            request.Status.Trim();

        assessment.Outcome =
            Normalize(
                request.Outcome);

        assessment.Determination =
            Normalize(
                request.Determination);

        assessment.ProgressPercent =
            request.ProgressPercent;

        assessment.ReadinessPercent =
            request.ReadinessPercent;

        assessment.AssessmentDate =
            request.AssessmentDate;

        assessment.RequireArtifactQaApproval =
            request.RequireArtifactQaApproval;

        var now =
            DateTime.UtcNow;

        if (request.TeamMembers is not null)
        {
            var teamError =
                ReplaceTeamMembers(
                    tenantDb,
                    assessment,
                    request.TeamMembers,
                    now);

            if (teamError is not null)
            {
                return BadRequest(
                    teamError);
            }
        }

        if (request.CustomFields is not null)
        {
            var customFieldError =
                ReplaceCustomFields(
                    tenantDb,
                    assessment,
                    request.CustomFields,
                    now);

            if (customFieldError is not null)
            {
                return BadRequest(
                    customFieldError);
            }
        }

        AdvanceVersion(
            assessment,
            current.UserId,
            now);

        var assessmentStarted =
            string.Equals(
                previousStatus,
                AssessmentStatuses.Scheduled,
                StringComparison.Ordinal) &&
            string.Equals(
                assessment.Status,
                AssessmentStatuses.InProgress,
                StringComparison.Ordinal);

        tenantDb.AssessmentRevisions.Add(
            CreateRevision(
                assessment,
                current,
                assessmentStarted
                    ? AssessmentRevisionEventTypes.AssessmentStarted
                    : AssessmentRevisionEventTypes.Updated,
                assessmentStarted
                    ? "Assessment started."
                    : null,
                now));

        try
        {
            await tenantDb.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment was modified by another operation. Reload it before retrying."
                });
        }
        return Results.Ok(
            ToDetail(assessment));
    }

    private static async Task<IResult>
        FinalizeAssessmentAsync(
            Guid organizationId,
            Guid assessmentId,
            FinalizeAssessmentRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await LoadAssessmentAsync(
                tenantDb,
                assessmentId,
                tracking: true,
                cancellationToken);

        if (assessment is null)
        {
            return Results.NotFound();
        }

        if (assessment.IsFinalized)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment is already finalized."
                });
        }

        if (assessment.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return ConcurrencyConflict(
                assessment);
        }

        var now =
            DateTime.UtcNow;

        assessment.Status =
            AssessmentStatuses.Completed;

        assessment.ProgressPercent =
            100m;

        assessment.Outcome =
            Normalize(
                request.Outcome);

        assessment.Determination =
            Normalize(
                request.Determination);

        assessment.IsFinalized =
            true;

        assessment.FinalizedAtUtc =
            now;

        assessment.FinalizedByUserId =
            current.UserId;

        AdvanceVersion(
            assessment,
            current.UserId,
            now);

        tenantDb.AssessmentRevisions.Add(
            CreateRevision(
                assessment,
                current,
                AssessmentRevisionEventTypes.Finalized,
                Normalize(request.Reason),
                now));

        try
        {
            await tenantDb.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment was modified by another operation. Reload it before retrying."
                });
        }

        return Results.Ok(
            ToDetail(assessment));
    }

    private static async Task<IResult>
        ReopenAssessmentAsync(
            Guid organizationId,
            Guid assessmentId,
            ReopenAssessmentRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        /*
         * Enforce target-organization isolation
         * before returning validation information.
         */
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        if (string.IsNullOrWhiteSpace(
                request.Reason))
        {
            return BadRequest(
                "A reason is required when reopening a finalized assessment.");
        }

        var assessment =
            await LoadAssessmentAsync(
                tenantDb,
                assessmentId,
                tracking: true,
                cancellationToken);

        if (assessment is null)
        {
            return Results.NotFound();
        }

        if (!assessment.IsFinalized)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "Only a finalized assessment can be reopened."
                });
        }

        if (assessment.ConcurrencyToken !=
            request.ExpectedConcurrencyToken)
        {
            return ConcurrencyConflict(
                assessment);
        }

        var now =
            DateTime.UtcNow;

        assessment.IsFinalized =
            false;

        assessment.Status =
            AssessmentStatuses.InProgress;

        /*
         * A reopened assessment begins a new
         * determination cycle. Historical final
         * values remain permanently preserved in
         * the prior revision snapshot.
         */
        assessment.Outcome =
            null;

        assessment.Determination =
            null;

        assessment.ReopenedAtUtc =
            now;

        assessment.ReopenedByUserId =
            current.UserId;

        AdvanceVersion(
            assessment,
            current.UserId,
            now);

        tenantDb.AssessmentRevisions.Add(
            CreateRevision(
                assessment,
                current,
                AssessmentRevisionEventTypes.Reopened,
                request.Reason.Trim(),
                now));

        try
        {
            await tenantDb.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment was modified by another operation. Reload it before retrying."
                });
        }

        return Results.Ok(
            ToDetail(assessment));
    }

    private static string?
        ValidateCreateRequest(
            CreateAssessmentRequest request)
    {
        if (string.IsNullOrWhiteSpace(
                request.Name))
        {
            return
                "Assessment name is required.";
        }

        if (request.Name.Trim().Length > 250)
        {
            return
                "Assessment name cannot exceed 250 characters.";
        }

        if (request.FrameworkId == Guid.Empty ||
            request.FrameworkVersionId ==
                Guid.Empty)
        {
            return
                "Framework and framework version identifiers are required.";
        }

        if (string.IsNullOrWhiteSpace(
                request.Framework) ||
            string.IsNullOrWhiteSpace(
                request.Level) ||
            string.IsNullOrWhiteSpace(
                request.Revision))
        {
            return
                "Framework display snapshot, level, and revision are required.";
        }

        if (string.IsNullOrWhiteSpace(
                request.AssessmentType))
        {
            return
                "Assessment type is required.";
        }

        if (
            !AssessmentRules
                .IsKnownAssessmentType(
                    request.AssessmentType.Trim())
        )
        {
            return
                "Assessment type is invalid. Allowed values: Gap, Mock, Official, Self-Assessment.";
        }
        var initialStatus =
            string.IsNullOrWhiteSpace(
                request.Status)
                ? AssessmentStatuses.InProgress
                : request.Status.Trim();

        if (!AssessmentRules
                .IsValidInitialStatus(
                    initialStatus))
        {
            return
                "The initial assessment status is invalid. Completed assessments must be created through finalization.";
        }

        if (!AssessmentRules
                .IsKnownCreationMode(
                    request.CreationMode))
        {
            return
                "A valid assessment creation mode is required.";
        }

        if (request.CreationMode is
                AssessmentCreationModes.OrganizationTemplate or
                AssessmentCreationModes.ProviderTemplate)
        {
            if (!request.SourceTemplateId.HasValue ||
                request.SourceTemplateId ==
                    Guid.Empty ||
                !request.SourceTemplateVersionId.HasValue ||
                request.SourceTemplateVersionId ==
                    Guid.Empty)
            {
                return
                    "Template creation requires immutable template and template version references.";
            }
        }

        if (string.Equals(
                request.CreationMode,
                AssessmentCreationModes.PreviousAssessment,
                StringComparison.Ordinal))
        {
            if (!request.SourceAssessmentId.HasValue ||
                request.SourceAssessmentId ==
                    Guid.Empty ||
                request.PreviousAssessment is null)
            {
                return
                    "Previous Assessment creation requires a source assessment and import options.";
            }

            if (!AssessmentRules
                    .IsKnownReconciliationMode(
                        request.PreviousAssessment
                            .ReconciliationMode))
            {
                return
                    "A valid reconciliation mode is required for Previous Assessment creation.";
            }
        }

        return null;
    }

    private static string?
        ValidateUpdateRequest(
            Assessment assessment,
            UpdateAssessmentRequest request)
    {
        var requestedStatus =
            request.Status?
                .Trim() ??
            string.Empty;

        if (
            string.Equals(
                assessment.Status,
                AssessmentStatuses.Scheduled,
                StringComparison.Ordinal) &&
            string.Equals(
                requestedStatus,
                AssessmentStatuses.InProgress,
                StringComparison.Ordinal) &&
            !AssessmentRules.CanStartAssessment(
                assessment.Status,
                assessment.WorkflowState,
                assessment.IsFinalized))
        {
            return
                "Assessment cannot start until preparation workflow is approved.";
        }

        if (string.IsNullOrWhiteSpace(
                request.Name))
        {
            return
                "Assessment name is required.";
        }

        if (request.Name.Trim().Length > 250)
        {
            return
                "Assessment name cannot exceed 250 characters.";
        }

        if (string.IsNullOrWhiteSpace(
                request.AssessmentType))
        {
            return
                "Assessment type is required.";
        }

        if (
            !string.Equals(
                request.AssessmentType.Trim(),
                assessment.AssessmentType,
                StringComparison.Ordinal) &&
            !AssessmentRules
                .IsKnownAssessmentType(
                    request.AssessmentType.Trim())
        )
        {
            return
                "Assessment type is invalid. Allowed values: Gap, Mock, Official, Self-Assessment.";
        }
        if (!AssessmentRules.IsKnownStatus(
                request.Status))
        {
            return
                "Assessment status is invalid.";
        }

        if (string.Equals(
                request.Status,
                AssessmentStatuses.Completed,
                StringComparison.Ordinal))
        {
            return
                "Use the finalization endpoint to complete an assessment.";
        }

        if (!AssessmentRules
                .CanTransitionStatus(
                    assessment.Status,
                    request.Status,
                    assessment.IsFinalized))
        {
            return
                $"Assessment status cannot transition from '{assessment.Status}' to '{request.Status}'.";
        }

        if (!AssessmentRules
                .IsValidPercentage(
                    request.ProgressPercent) ||
            !AssessmentRules
                .IsValidPercentage(
                    request.ReadinessPercent))
        {
            return
                "Progress and readiness values must be between 0 and 100.";
        }

        return null;
    }

    private static string?
        ApplyInitialTeam(
            Assessment assessment,
            IReadOnlyList<AssessmentTeamMemberRequest>?
                requestedMembers,
            Assessment? sourceAssessment,
            PreviousAssessmentImportOptions?
                previousOptions,
            Guid creatorUserId,
            DateTime now)
    {
        var members =
            new Dictionary<
                Guid,
                AssessmentTeamMemberRequest>();

        if (sourceAssessment is not null &&
            previousOptions?.CopyTeam == true)
        {
            foreach (
                var sourceMember
                in sourceAssessment.TeamMembers
                    .Where(x => x.IsActive))
            {
                members[sourceMember.UserId] =
                    new AssessmentTeamMemberRequest(
                        sourceMember.UserId,
                        sourceMember.Role);
            }
        }

        if (requestedMembers is not null)
        {
            var validation =
                ValidateTeamMembers(
                    requestedMembers,
                    requireOwner: false);

            if (validation is not null)
            {
                return validation;
            }

            foreach (
                var requested
                in requestedMembers)
            {
                members[requested.UserId] =
                    requested;
            }
        }

        /*
         * The creator always owns the newly
         * created assessment. Ownership can
         * subsequently be transferred through
         * assessment.manage while preserving at
         * least one owner.
         */
        members[creatorUserId] =
            new AssessmentTeamMemberRequest(
                creatorUserId,
                AssessmentTeamRoles.Owner);

        foreach (var member in members.Values)
        {
            assessment.TeamMembers.Add(
                new AssessmentTeamMember
                {
                    AssessmentId =
                        assessment.Id,

                    UserId =
                        member.UserId,

                    Role =
                        member.Role.Trim(),

                    IsActive =
                        true,

                    AddedAtUtc =
                        now
                });
        }

        return null;
    }

    private static string?
        ReplaceTeamMembers(
            TenantDbContext tenantDb,
            Assessment assessment,
            IReadOnlyList<AssessmentTeamMemberRequest>
                requestedMembers,
            DateTime now)
    {
        var validation =
            ValidateTeamMembers(
                requestedMembers,
                requireOwner: true);

        if (validation is not null)
        {
            return validation;
        }

        tenantDb.AssessmentTeamMembers
            .RemoveRange(
                assessment.TeamMembers);

        assessment.TeamMembers.Clear();

        foreach (
            var member in requestedMembers)
        {
            assessment.TeamMembers.Add(
                new AssessmentTeamMember
                {
                    AssessmentId =
                        assessment.Id,

                    UserId =
                        member.UserId,

                    Role =
                        member.Role.Trim(),

                    IsActive =
                        true,

                    AddedAtUtc =
                        now
                });
        }

        return null;
    }

    private static string?
        ValidateTeamMembers(
            IReadOnlyList<AssessmentTeamMemberRequest>
                members,
            bool requireOwner)
    {
        if (members.Any(
                x =>
                    x.UserId == Guid.Empty))
        {
            return
                "Assessment team user identifiers cannot be empty.";
        }

        if (members.Any(
                x =>
                    !AssessmentRules
                        .IsKnownTeamRole(
                            x.Role?.Trim())))
        {
            return
                "Assessment team contains an invalid role.";
        }

        if (members
            .GroupBy(x => x.UserId)
            .Any(x => x.Count() > 1))
        {
            return
                "An assessment team cannot contain the same user more than once.";
        }

        if (requireOwner &&
            !members.Any(
                x =>
                    string.Equals(
                        x.Role,
                        AssessmentTeamRoles.Owner,
                        StringComparison.Ordinal)))
        {
            return
                "An assessment must retain at least one Owner.";
        }

        return null;
    }

    private static string?
        ApplyInitialCustomFields(
            Assessment assessment,
            IReadOnlyList<AssessmentCustomFieldRequest>?
                requestedFields,
            Assessment? sourceAssessment,
            PreviousAssessmentImportOptions?
                previousOptions,
            DateTime now)
    {
        var fields =
            new Dictionary<
                string,
                AssessmentCustomFieldRequest>(
                    StringComparer.OrdinalIgnoreCase);

        if (sourceAssessment is not null &&
            previousOptions?.CopyCustomFields == true)
        {
            foreach (
                var sourceField
                in sourceAssessment.CustomFields)
            {
                fields[sourceField.Key] =
                    new AssessmentCustomFieldRequest(
                        sourceField.Key,
                        sourceField.Label,
                        sourceField.ValueType,
                        sourceField.Value,
                        sourceField.SortOrder);
            }
        }

        if (requestedFields is not null)
        {
            var validation =
                ValidateCustomFields(
                    requestedFields);

            if (validation is not null)
            {
                return validation;
            }

            foreach (
                var field in requestedFields)
            {
                fields[field.Key.Trim()] =
                    field;
            }
        }

        foreach (
            var field in fields.Values
                .OrderBy(x => x.SortOrder))
        {
            assessment.CustomFields.Add(
                CreateCustomField(
                    assessment.Id,
                    field,
                    now));
        }

        return null;
    }

    private static string?
        ReplaceCustomFields(
            TenantDbContext tenantDb,
            Assessment assessment,
            IReadOnlyList<AssessmentCustomFieldRequest>
                requestedFields,
            DateTime now)
    {
        var validation =
            ValidateCustomFields(
                requestedFields);

        if (validation is not null)
        {
            return validation;
        }

        tenantDb.AssessmentCustomFields
            .RemoveRange(
                assessment.CustomFields);

        assessment.CustomFields.Clear();

        foreach (
            var field in requestedFields
                .OrderBy(x => x.SortOrder))
        {
            assessment.CustomFields.Add(
                CreateCustomField(
                    assessment.Id,
                    field,
                    now));
        }

        return null;
    }

    private static string?
        ValidateCustomFields(
            IReadOnlyList<AssessmentCustomFieldRequest>
                fields)
    {
        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(
                    field.Key) ||
                !CustomFieldKeyPattern.IsMatch(
                    field.Key.Trim()))
            {
                return
                    "Custom field keys must contain only letters, numbers, periods, underscores, or hyphens and must begin with a letter or number.";
            }

            if (string.IsNullOrWhiteSpace(
                    field.Label) ||
                field.Label.Trim().Length > 200)
            {
                return
                    "Custom field labels are required and cannot exceed 200 characters.";
            }

            if (string.IsNullOrWhiteSpace(
                    field.ValueType) ||
                field.ValueType.Trim().Length > 50)
            {
                return
                    "Custom field value types are required and cannot exceed 50 characters.";
            }

            if (field.Value?.Length > 8000)
            {
                return
                    "Custom field values cannot exceed 8000 characters.";
            }
        }

        if (fields
            .GroupBy(
                x => x.Key.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .Any(x => x.Count() > 1))
        {
            return
                "Custom field keys must be unique within an assessment.";
        }

        return null;
    }

    private static AssessmentCustomField
        CreateCustomField(
            Guid assessmentId,
            AssessmentCustomFieldRequest field,
            DateTime now) =>
        new()
        {
            AssessmentId =
                assessmentId,

            Key =
                field.Key.Trim(),

            Label =
                field.Label.Trim(),

            ValueType =
                field.ValueType.Trim(),

            Value =
                Normalize(field.Value),

            SortOrder =
                field.SortOrder,

            CreatedAtUtc =
                now
        };

    private static void AdvanceVersion(
        Assessment assessment,
        Guid userId,
        DateTime now)
    {
        assessment.VersionNumber++;

        assessment.ConcurrencyToken =
            Guid.NewGuid();

        assessment.UpdatedByUserId =
            userId;

        assessment.UpdatedAtUtc =
            now;
    }

    private static AssessmentRevision
        CreateRevision(
            Assessment assessment,
            ActiveSecurityContext current,
            string eventType,
            string? reason,
            DateTime now)
    {
        return new AssessmentRevision
        {
            AssessmentId =
                assessment.Id,

            VersionNumber =
                assessment.VersionNumber,

            EventType =
                eventType,

            SnapshotJson =
                BuildSnapshot(
                    assessment),

            Reason =
                Normalize(reason),

            ChangedByUserId =
                current.UserId,

            TargetOrganizationId =
                current.TargetOrganizationId,

            ActorOrganizationId =
                current.ActorOrganizationId,

            AccessPath =
                current.AccessPath.ToString(),

            Designation =
                current.Designation?.ToString(),

            AccessGrantId =
                current.AccessGrantId,

            OccurredAtUtc =
                now
        };
    }

    private static string BuildSnapshot(
        Assessment assessment)
    {
        return JsonSerializer.Serialize(
            new
            {
                assessment.Id,
                assessment.Name,
                assessment.Description,
                assessment.FrameworkId,
                assessment.FrameworkVersionId,
                assessment.Framework,
                assessment.Level,
                assessment.Revision,
                assessment.AssessmentType,
                assessment.Status,
                assessment.Outcome,
                assessment.Determination,
                assessment.ProgressPercent,
                assessment.ReadinessPercent,
                assessment.RequireArtifactQaApproval,
                assessment.CreationMode,
                assessment.SourceTemplateId,
                assessment.SourceTemplateVersionId,
                assessment.SourceAssessmentId,
                assessment.AssessmentDate,
                assessment.TenantReviewDueDate,
                assessment.ReadinessReviewDueDate,
                assessment.ArtifactDueDate,
                assessment.C3PaoOrganizationId,
                assessment.IsFinalized,
                assessment.FinalizedAtUtc,
                assessment.FinalizedByUserId,
                assessment.ReopenedAtUtc,
                assessment.ReopenedByUserId,
                assessment.VersionNumber,

                TeamMembers =
                    assessment.TeamMembers
                        .Where(x => x.IsActive)
                        .OrderBy(x => x.UserId)
                        .Select(
                            x => new
                            {
                                x.UserId,
                                x.Role
                            }),

                Assessors =
                    assessment.AssessorAssignments
                        .Where(x => x.IsActive)
                        .OrderByDescending(x => x.IsLead)
                        .ThenBy(x => x.AssessorUserId)
                        .Select(
                            x => new
                            {
                                x.AssessorUserId,
                                x.IsLead,
                                x.AssignedAtUtc
                            }),
                CustomFields =
                    assessment.CustomFields
                        .OrderBy(x => x.SortOrder)
                        .ThenBy(x => x.Key)
                        .Select(
                            x => new
                            {
                                x.Key,
                                x.Label,
                                x.ValueType,
                                x.Value,
                                x.SortOrder
                            })
            });
    }

    private static async Task<Assessment?>
        LoadAssessmentAsync(
            TenantDbContext tenantDb,
            Guid assessmentId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        IQueryable<Assessment> query =
            tenantDb.Assessments
                .Include(x => x.TeamMembers)
                .Include(x => x.CustomFields)
                .Include(x => x.LineageEntries)
                .Include(x => x.AssessorAssignments);

        if (!tracking)
        {
            query =
                query.AsNoTracking();
        }

        return await query
            .SingleOrDefaultAsync(
                x => x.Id == assessmentId,
                cancellationToken);
    }

    private static AssessmentSummaryResponse
        ToSummary(
            Assessment assessment) =>
        new(
            assessment.Id,
            assessment.Name,
            assessment.FrameworkId,
            assessment.FrameworkVersionId,
            assessment.Framework,
            assessment.Level,
            assessment.Revision,
            assessment.AssessmentType,
            assessment.Status,
            assessment.Outcome,
            assessment.ProgressPercent,
            assessment.ReadinessPercent,
            assessment.IsFinalized,
            assessment.VersionNumber,
            assessment.ConcurrencyToken,
            assessment.CreatedAtUtc,
            assessment.UpdatedAtUtc);

    private static AssessmentDetailResponse
        ToDetail(
            Assessment assessment) =>
        new(
            assessment.Id,
            assessment.Name,
            assessment.Description,
            assessment.FrameworkId,
            assessment.FrameworkVersionId,
            assessment.Framework,
            assessment.Level,
            assessment.Revision,
            assessment.AssessmentType,
            assessment.Status,
            assessment.Outcome,
            assessment.Determination,
            assessment.ProgressPercent,
            assessment.ReadinessPercent,
            assessment.RequireArtifactQaApproval,
            assessment.CreationMode,
            assessment.SourceTemplateId,
            assessment.SourceTemplateVersionId,
            assessment.SourceAssessmentId,
            assessment.AssessmentDate,
            assessment.IsFinalized,
            assessment.FinalizedAtUtc,
            assessment.FinalizedByUserId,
            assessment.ReopenedAtUtc,
            assessment.ReopenedByUserId,
            assessment.VersionNumber,
            assessment.ConcurrencyToken,
            assessment.CreatedByUserId,
            assessment.UpdatedByUserId,
            assessment.CreatedAtUtc,
            assessment.UpdatedAtUtc,

            assessment.TeamMembers
                .Where(x => x.IsActive)
                .OrderBy(x => x.Role)
                .ThenBy(x => x.UserId)
                .Select(
                    x =>
                        new AssessmentTeamMemberResponse(
                            x.Id,
                            x.UserId,
                            x.Role,
                            x.IsActive))
                .ToList(),

            assessment.CustomFields
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Key)
                .Select(
                    x =>
                        new AssessmentCustomFieldResponse(
                            x.Id,
                            x.Key,
                            x.Label,
                            x.ValueType,
                            x.Value,
                            x.SortOrder))
                .ToList(),

            assessment.LineageEntries
                .OrderBy(x => x.CreatedAtUtc)
                .Select(
                    x =>
                        new AssessmentLineageResponse(
                            x.Id,
                            x.SourceAssessmentId,
                            x.SourceFrameworkId,
                            x.SourceFrameworkVersionId,
                            x.CreationMode,
                            x.ReconciliationMode,
                            x.CopiedTeam,
                            x.CopiedCustomFields,
                            x.CopiedQaOverride,
                            x.CarryForwardOpenPoam,
                            x.Notes,
                            x.CreatedByUserId,
                            x.CreatedAtUtc))
                .ToList());

    private static IResult BadRequest(
        string message) =>
        Results.BadRequest(
            new
            {
                error = message
            });

    private static IResult
        ConcurrencyConflict(
            Assessment assessment) =>
        Results.Conflict(
            new
            {
                error =
                    "The assessment has changed since it was loaded. Reload it before retrying.",

                concurrencyToken =
                    assessment.ConcurrencyToken,

                versionNumber =
                    assessment.VersionNumber
            });

    private static string? Normalize(
        string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
}
