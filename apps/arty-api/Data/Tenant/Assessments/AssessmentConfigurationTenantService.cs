using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Assessments;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

internal sealed class AssessmentConfigurationTenantService
{
    public async Task<AssessmentConfigurationTenantSnapshot?>
        GetAsync(
            TenantDbContext db,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        var assessment =
            await db.Assessments
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                        assessmentId)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.Name,
                            x.Description,
                            x.Framework,
                            x.Level,
                            x.Revision,
                            x.AssessmentType,
                            x.Status,
                            x.AssessmentDate,
                            x.TenantReviewDueDate,
                            x.ReadinessReviewDueDate,
                            x.ArtifactDueDate,
                            x.C3PaoOrganizationId,
                            x.VersionNumber,
                            x.ConcurrencyToken
                        })
                .SingleOrDefaultAsync(
                    cancellationToken);

        if (assessment is null)
        {
            return null;
        }

        var assessors =
            await db
                .Set<AssessmentAssessorAssignment>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsActive)
                .OrderByDescending(
                    x => x.IsLead)
                .ThenBy(
                    x => x.AssignedAtUtc)
                .Select(
                    x =>
                        new AssessmentConfigurationTenantAssessor(
                            x.Id,
                            x.AssessorUserId,
                            x.IsLead,
                            x.AssignedAtUtc,
                            x.ConcurrencyToken))
                .ToArrayAsync(
                    cancellationToken);

        var resources =
            await (
                from assignment
                    in db
                        .Set<AssessmentResourceAssignment>()
                        .AsNoTracking()
                join role
                    in db
                        .Set<ResourceRoleDefinition>()
                        .AsNoTracking()
                    on assignment
                        .ResourceRoleDefinitionId
                    equals role.Id
                where
                    assignment.AssessmentId ==
                        assessmentId &&
                    assignment.IsActive
                orderby
                    assignment.IsPrimary descending,
                    role.Name,
                    assignment.AssignedAtUtc
                select
                    new AssessmentConfigurationTenantResource(
                        assignment.Id,
                        role.Id,
                        role.RoleKey,
                        role.Name,
                        assignment.AssignedUserId,
                        assignment.IsPrimary,
                        assignment.EffectiveFromUtc,
                        assignment.EffectiveToUtc,
                        assignment.AssignmentReason,
                        assignment.AssignedAtUtc,
                        assignment.ConcurrencyToken)
            )
            .ToArrayAsync(
                cancellationToken);

        return new AssessmentConfigurationTenantSnapshot(
            assessment.Id,
            assessment.Name,
            assessment.Description,
            assessment.Framework,
            assessment.Level,
            assessment.Revision,
            assessment.AssessmentType,
            assessment.Status,
            assessment.AssessmentDate,
            assessment.TenantReviewDueDate,
            assessment.ReadinessReviewDueDate,
            assessment.ArtifactDueDate,
            assessment.C3PaoOrganizationId,
            assessors,
            resources,
            assessment.VersionNumber,
            assessment.ConcurrencyToken);
    }

    public async Task UpdateConfigurationAsync(
        TenantDbContext db,
        Guid assessmentId,
        UpdateAssessmentConfigurationRequest request,
        ActiveSecurityContext current,
        CancellationToken cancellationToken =
            default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var assessment =
            await LoadMutableAsync(
                db,
                assessmentId,
                request.ExpectedConcurrencyToken,
                cancellationToken);

        var assessmentDate =
            NormalizeDate(
                request.AssessmentDate);

        var tenantReviewDueDate =
            NormalizeDate(
                request.TenantReviewDueDate);

        var readinessReviewDueDate =
            NormalizeDate(
                request.ReadinessReviewDueDate);

        var artifactDueDate =
            NormalizeDate(
                request.ArtifactDueDate);

        if (
            !AssessmentConfigurationRules
                .AreDueDatesOrdered(
                    tenantReviewDueDate,
                    readinessReviewDueDate,
                    artifactDueDate,
                    assessmentDate))
        {
            throw Validation(
                "Assessment due dates must follow Tenant Review, Readiness Review, Artifact, then Assessment date order.");
        }

        if (
            request.C3PaoOrganizationId ==
                Guid.Empty)
        {
            throw Validation(
                "C3PAO organization identifier cannot be empty.");
        }

        assessment.AssessmentDate =
            assessmentDate;

        assessment.TenantReviewDueDate =
            tenantReviewDueDate;

        assessment.ReadinessReviewDueDate =
            readinessReviewDueDate;

        assessment.ArtifactDueDate =
            artifactDueDate;

        assessment.C3PaoOrganizationId =
            request.C3PaoOrganizationId;

        AdvanceAssessment(
            db,
            assessment,
            current,
            AssessmentRevisionEventTypes
                .ConfigurationUpdated,
            "Assessment scheduling and C3PAO configuration updated.");

        await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task ReplaceAssessorsAsync(
        TenantDbContext db,
        Guid assessmentId,
        ReplaceAssessmentAssessorsRequest request,
        ActiveSecurityContext current,
        CancellationToken cancellationToken =
            default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        if (request.Assessors is null)
        {
            throw Validation(
                "Assessor selection is required.");
        }

        if (
            request.Assessors.Any(
                x =>
                    x.UserId ==
                        Guid.Empty))
        {
            throw Validation(
                "Assessor user identifiers cannot be empty.");
        }

        if (
            request.Assessors
                .GroupBy(
                    x => x.UserId)
                .Any(
                    group =>
                        group.Count() >
                            1))
        {
            throw Validation(
                "The same assessor cannot be assigned more than once.");
        }

        if (
            request.Assessors.Count(
                x => x.IsLead) >
            1)
        {
            throw Validation(
                "Only one active assessor can be designated Lead.");
        }

        var assessment =
            await LoadMutableAsync(
                db,
                assessmentId,
                request.ExpectedConcurrencyToken,
                cancellationToken);

        var now =
            DateTime.UtcNow;

        foreach (
            var existing
            in assessment
                .AssessorAssignments
                .Where(
                    x => x.IsActive))
        {
            existing.IsActive =
                false;

            existing.IsLead =
                false;

            existing.RemovedByUserId =
                current.UserId;

            existing.RemovedAtUtc =
                now;

            existing.ConcurrencyToken =
                Guid.NewGuid();
        }

        foreach (
            var requested
            in request.Assessors)
        {
            assessment.AssessorAssignments.Add(
                new AssessmentAssessorAssignment
                {
                    AssessmentId =
                        assessment.Id,

                    AssessorUserId =
                        requested.UserId,

                    IsLead =
                        requested.IsLead,

                    IsActive =
                        true,

                    AssignedByUserId =
                        current.UserId,

                    AssignedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });
        }

        AdvanceAssessment(
            db,
            assessment,
            current,
            AssessmentRevisionEventTypes
                .AssessorsUpdated,
            "Assessment assessor assignments updated.");

        await SaveAsync(
            db,
            cancellationToken);
    }

    private static async Task<Assessment>
        LoadMutableAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken)
    {
        var assessment =
            await db.Assessments
                .Include(
                    x =>
                        x.AssessorAssignments)
                .Include(
                    x =>
                        x.Revisions)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                        assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "Assessment was not found.");

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "Finalized assessments cannot change configuration or assessor assignments.");
        }

        if (
            assessment.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "The assessment changed concurrently. Reload it before retrying.");
        }

        return assessment;
    }

    private static DateTime? NormalizeDate(
        DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return DateTime.SpecifyKind(
            value.Value.Date,
            DateTimeKind.Utc);
    }

    private static void AdvanceAssessment(
        TenantDbContext db,
        Assessment assessment,
        ActiveSecurityContext current,
        string eventType,
        string reason)
    {
        var now =
            DateTime.UtcNow;

        assessment.VersionNumber++;

        assessment.ConcurrencyToken =
            Guid.NewGuid();

        assessment.UpdatedByUserId =
            current.UserId;

        assessment.UpdatedAtUtc =
            now;

        db.AssessmentRevisions.Add(
            new AssessmentRevision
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
                    reason,

                ChangedByUserId =
                    current.UserId,

                TargetOrganizationId =
                    current.TargetOrganizationId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?
                        .ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                OccurredAtUtc =
                    now
            });
    }

    private static string BuildSnapshot(
        Assessment assessment) =>
        JsonSerializer.Serialize(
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
                assessment.WorkflowState,
                assessment.AssessmentDate,
                assessment.TenantReviewDueDate,
                assessment.ReadinessReviewDueDate,
                assessment.ArtifactDueDate,
                assessment.C3PaoOrganizationId,
                assessment.ProgressPercent,
                assessment.ReadinessPercent,
                assessment.CurrentScore,
                assessment.MaximumScore,
                assessment.IsFinalized,
                assessment.VersionNumber,

                Assessors =
                    assessment
                        .AssessorAssignments
                        .Where(
                            x => x.IsActive)
                        .OrderByDescending(
                            x => x.IsLead)
                        .ThenBy(
                            x => x.AssessorUserId)
                        .Select(
                            x =>
                                new
                                {
                                    x.AssessorUserId,
                                    x.IsLead,
                                    x.AssignedAtUtc
                                })
            });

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
            throw new AssessmentConfigurationTenantException(
                StatusCodes.Status409Conflict,
                "assessment.configuration.concurrent",
                "The assessment changed concurrently.",
                exception);
        }
        catch (
            DbUpdateException
                exception)
        {
            throw new AssessmentConfigurationTenantException(
                StatusCodes.Status409Conflict,
                "assessment.configuration.persistence_conflict",
                "The assessment configuration violated a persistence constraint.",
                exception);
        }
    }

    private static
        AssessmentConfigurationTenantException
        Validation(
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            "assessment.configuration.validation",
            message);

    private static
        AssessmentConfigurationTenantException
        NotFound(
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            "assessment.configuration.not_found",
            message);

    private static
        AssessmentConfigurationTenantException
        Conflict(
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            "assessment.configuration.conflict",
            message);
}

internal sealed class
    AssessmentConfigurationTenantException
    : Exception
{
    public AssessmentConfigurationTenantException(
        int statusCode,
        string code,
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}