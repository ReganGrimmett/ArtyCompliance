using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Poam;

public sealed class PoamCloseoutTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public PoamCloseoutTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext;
    }

    public async Task<IReadOnlyList<AssessmentPoamEvidenceLink>>
        ListEvidenceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            bool includeRevoked = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequirePlanAsync(
            db,
            planId,
            cancellationToken);

        var query =
            db.Set<AssessmentPoamEvidenceLink>()
                .AsNoTracking()
                .Where(x => x.PlanId == planId);

        if (!includeRevoked)
        {
            query =
                query.Where(x => !x.IsRevoked);
        }

        return await query
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<AssessmentPoamEvidenceLink>
        AddEvidenceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            CreatePoamEvidenceLinkRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                planId,
                cancellationToken);

        await RequireMutableAssessmentAsync(
            db,
            plan.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            plan.ConcurrencyToken,
            request.ExpectedPlanConcurrencyToken);

        RequireMutablePlan(plan);

        var linkType =
            RequireText(
                request.LinkType,
                nameof(request.LinkType),
                100);

        if (!PoamEvidenceLinkTypes.All.Contains(
                linkType))
        {
            throw Validation(
                $"Unsupported POA&M evidence link type '{linkType}'.");
        }

        await ValidateScopeAsync(
            db,
            plan,
            request.PoamItemId,
            request.MilestoneId,
            cancellationToken);

        await ValidateTargetAsync(
            db,
            plan,
            linkType,
            request.TargetId,
            request.TargetVersionId,
            cancellationToken);

        var link =
            new AssessmentPoamEvidenceLink
            {
                PlanId =
                    plan.Id,

                PoamItemId =
                    request.PoamItemId,

                MilestoneId =
                    request.MilestoneId,

                LinkType =
                    linkType,

                TargetId =
                    request.TargetId,

                TargetVersionId =
                    request.TargetVersionId,

                TargetStableKey =
                    OptionalText(
                        request.TargetStableKey,
                        300),

                Notes =
                    OptionalText(
                        request.Notes,
                        4000),

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        db.Set<AssessmentPoamEvidenceLink>()
            .Add(link);

        TouchPlan(
            plan,
            current.UserId);

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "EvidenceLink",
            link.Id,
            "Created",
            link);

        await SaveAsync(
            db,
            cancellationToken);

        return link;
    }

    public async Task RevokeEvidenceAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid evidenceLinkId,
        RevokePoamEvidenceLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var link =
            await db
                .Set<AssessmentPoamEvidenceLink>()
                .SingleOrDefaultAsync(
                    x => x.Id == evidenceLinkId,
                    cancellationToken) ??
            throw NotFound(
                "POA&M evidence link was not found.");

        var plan =
            await RequirePlanAsync(
                db,
                link.PlanId,
                cancellationToken);

        await RequireMutableAssessmentAsync(
            db,
            plan.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            plan.ConcurrencyToken,
            request.ExpectedPlanConcurrencyToken);

        RequireMutablePlan(plan);

        if (link.IsRevoked)
        {
            throw Conflict(
                "POA&M evidence link is already revoked.");
        }

        link.IsRevoked =
            true;

        link.RevokedByUserId =
            current.UserId;

        link.RevokedAtUtc =
            DateTime.UtcNow;

        link.RevocationReason =
            RequireText(
                request.Reason,
                nameof(request.Reason),
                2000);

        TouchPlan(
            plan,
            current.UserId);

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "EvidenceLink",
            link.Id,
            "Revoked",
            link);

        await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task<IReadOnlyList<AssessmentPoamCloseoutAssessment>>
        ListCloseoutAssessmentsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequirePlanAsync(
            db,
            planId,
            cancellationToken);

        return await db
            .Set<AssessmentPoamCloseoutAssessment>()
            .AsNoTracking()
            .Where(x => x.PlanId == planId)
            .OrderBy(x => x.AttemptNumber)
            .ToListAsync(cancellationToken);
    }

    public async Task<PoamCloseoutAssessmentResult>
        RecordCloseoutAssessmentAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            RecordPoamCloseoutAssessmentRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                planId,
                cancellationToken);

        await RequireMutableAssessmentAsync(
            db,
            plan.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            plan.ConcurrencyToken,
            request.ExpectedPlanConcurrencyToken);

        if (plan.IsArchived)
        {
            throw Conflict(
                "Archived POA&M plans cannot receive closeout assessments.");
        }

        if (plan.PurposeKey !=
            PoamPurposeKeys.CmmcConditional)
        {
            throw Conflict(
                "CMMC closeout assessment records apply only to Conditional-status POA&M plans.");
        }

        if (plan.Status !=
            PoamPlanStates.ReadyForCloseout)
        {
            throw Conflict(
                "The POA&M plan must be ReadyForCloseout before a closeout assessment can be recorded.");
        }

        if (string.IsNullOrWhiteSpace(
                plan.AssessmentTrackKey))
        {
            throw Conflict(
                "The POA&M plan does not contain an assessment-track snapshot.");
        }

        var performedAtUtc =
            request.PerformedAtUtc
                .ToUniversalTime();

        if (plan.ConditionalStatusDateUtc.HasValue &&
            performedAtUtc <
                plan.ConditionalStatusDateUtc.Value)
        {
            throw Validation(
                "Closeout assessment cannot precede the Conditional status date.");
        }

        if (plan.CloseoutDueAtUtc.HasValue &&
            performedAtUtc >
                plan.CloseoutDueAtUtc.Value)
        {
            throw Conflict(
                "The CMMC POA&M closeout window has expired.");
        }

        var authorityResult =
            CmmcCloseoutRules.ValidateAuthority(
                plan.AssessmentTrackKey,
                request.AuthorityKind);

        if (!authorityResult.IsValid)
        {
            throw Forbidden(
                authorityResult.Reason);
        }

        var items =
            await db
                .Set<AssessmentPoamItem>()
                .Where(
                    x =>
                        x.PlanId == plan.Id &&
                        !x.IsArchived)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Id)
                .ToListAsync(cancellationToken);

        if (items.Count == 0)
        {
            throw Conflict(
                "A Conditional-status POA&M cannot close out without POA&M items.");
        }

        var results =
            new List<AssessmentPoamCloseoutItemResult>();

        var allRemediated =
            true;

        foreach (var item in items)
        {
            if (!item.AssessmentFrameworkNodeId.HasValue)
            {
                throw Conflict(
                    "Every Conditional-status POA&M item must be linked to an assessment framework node.");
            }

            var node =
                await db
                    .Set<AssessmentFrameworkNode>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                item.AssessmentFrameworkNodeId.Value &&
                            x.AssessmentId ==
                                plan.AssessmentId,
                        cancellationToken) ??
                throw NotFound(
                    "A POA&M assessment framework node was not found.");

            var determination =
                node.Determination?
                    .Trim() ??
                string.Empty;

            var remediated =
                string.Equals(
                    determination,
                    "MET",
                    StringComparison.OrdinalIgnoreCase) &&
                item.Status ==
                    PoamItemStates.Closed;

            allRemediated &=
                remediated;

            results.Add(
                new AssessmentPoamCloseoutItemResult
                {
                    PoamItemId =
                        item.Id,

                    AssessmentFrameworkNodeId =
                        node.Id,

                    RequirementStableKeySnapshot =
                        item.RequirementStableKey,

                    DeterminationSnapshot =
                        determination,

                    IsRemediated =
                        remediated,

                    CreatedAtUtc =
                        DateTime.UtcNow
                });
        }

        var attemptNumber =
            (await db
                .Set<AssessmentPoamCloseoutAssessment>()
                .Where(x => x.PlanId == plan.Id)
                .Select(x => (int?)x.AttemptNumber)
                .MaxAsync(cancellationToken) ??
             0) + 1;

        var outcome =
            allRemediated
                ? CmmcCloseoutOutcomes.Successful
                : CmmcCloseoutOutcomes.Failed;

        var closeout =
            new AssessmentPoamCloseoutAssessment
            {
                PlanId =
                    plan.Id,

                AttemptNumber =
                    attemptNumber,

                AssessmentTrackKey =
                    plan.AssessmentTrackKey,

                AuthorityKind =
                    request.AuthorityKind,

                Outcome =
                    outcome,

                PerformedAtUtc =
                    performedAtUtc,

                RecordedAtUtc =
                    DateTime.UtcNow,

                RecordedByUserId =
                    current.UserId,

                AuthorityOrganizationId =
                    request.AuthorityOrganizationId,

                Notes =
                    OptionalText(
                        request.Notes,
                        4000),

                SnapshotJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            plan.Id,
                            plan.AssessmentId,
                            plan.PlanKey,
                            plan.ComplianceLevelKey,
                            plan.AssessmentTrackKey,
                            plan.PolicyProfile,
                            plan.ConditionalStatusDateUtc,
                            plan.CloseoutDueAtUtc,
                            Authority =
                                authorityResult,
                            Outcome =
                                outcome,
                            Items =
                                results.Select(
                                    x => new
                                    {
                                        x.PoamItemId,
                                        x.AssessmentFrameworkNodeId,
                                        x.RequirementStableKeySnapshot,
                                        x.DeterminationSnapshot,
                                        x.IsRemediated
                                    })
                        })
            };

        db.Set<AssessmentPoamCloseoutAssessment>()
            .Add(closeout);

        foreach (var result in results)
        {
            result.CloseoutAssessmentId =
                closeout.Id;

            db.Set<AssessmentPoamCloseoutItemResult>()
                .Add(result);
        }

        TouchPlan(
            plan,
            current.UserId);

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "CloseoutAssessment",
            closeout.Id,
            "Recorded",
            closeout);

        await SaveAsync(
            db,
            cancellationToken);

        return new(
            closeout.Id,
            plan.Id,
            closeout.AttemptNumber,
            closeout.AssessmentTrackKey,
            closeout.AuthorityKind,
            closeout.Outcome,
            closeout.PerformedAtUtc);
    }

    public async Task<PoamPlanResult>
        ClosePlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            ClosePoamPlanRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                planId,
                cancellationToken);

        await RequireMutableAssessmentAsync(
            db,
            plan.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            plan.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (plan.Status !=
            PoamPlanStates.ReadyForCloseout)
        {
            throw Conflict(
                "Only a ReadyForCloseout POA&M plan can be closed.");
        }

        if (plan.PurposeKey ==
            PoamPurposeKeys.CmmcConditional)
        {
            var successfulCloseout =
                await db
                    .Set<AssessmentPoamCloseoutAssessment>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.PlanId ==
                                plan.Id &&
                            x.Outcome ==
                                CmmcCloseoutOutcomes.Successful)
                    .OrderByDescending(
                        x => x.AttemptNumber)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (successfulCloseout is null)
            {
                throw Conflict(
                    "A successful CMMC POA&M closeout assessment is required before plan closure.");
            }

            if (plan.CloseoutDueAtUtc.HasValue &&
                successfulCloseout.PerformedAtUtc >
                    plan.CloseoutDueAtUtc.Value)
            {
                throw Conflict(
                    "The successful closeout assessment occurred after the permitted closeout deadline.");
            }

            var authority =
                CmmcCloseoutRules.ValidateAuthority(
                    plan.AssessmentTrackKey,
                    successfulCloseout.AuthorityKind);

            if (!authority.IsValid)
            {
                throw Conflict(
                    "The recorded closeout assessment does not have the required CMMC authority.");
            }
        }

        plan.Status =
            PoamPlanStates.Closed;

        plan.ClosedAtUtc =
            DateTime.UtcNow;

        plan.ClosedByUserId =
            current.UserId;

        plan.UpdatedAtUtc =
            DateTime.UtcNow;

        plan.UpdatedByUserId =
            current.UserId;

        plan.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Plan",
            plan.Id,
            "Closed",
            plan);

        await SaveAsync(
            db,
            cancellationToken);

        return new(
            plan.Id,
            plan.AssessmentId,
            plan.PlanKey,
            plan.PurposeKey,
            plan.Status,
            plan.ComplianceLevelKey,
            plan.AssessmentTrackKey,
            plan.PolicyProfile,
            plan.ConditionalStatusDateUtc,
            plan.CloseoutDueAtUtc,
            plan.IsArchived,
            plan.ConcurrencyToken);
    }

    private static async Task ValidateScopeAsync(
        TenantDbContext db,
        AssessmentPoamPlan plan,
        Guid? itemId,
        Guid? milestoneId,
        CancellationToken cancellationToken)
    {
        if (itemId.HasValue)
        {
            var itemExists =
                await db.Set<AssessmentPoamItem>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id == itemId.Value &&
                            x.PlanId == plan.Id,
                        cancellationToken);

            if (!itemExists)
            {
                throw NotFound(
                    "POA&M item was not found in the selected plan.");
            }
        }

        if (milestoneId.HasValue)
        {
            var milestone =
                await db.Set<AssessmentPoamMilestone>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x => x.Id == milestoneId.Value,
                        cancellationToken) ??
                throw NotFound(
                    "POA&M milestone was not found.");

            var milestoneItemInPlan =
                await db.Set<AssessmentPoamItem>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                milestone.PoamItemId &&
                            x.PlanId ==
                                plan.Id,
                        cancellationToken);

            if (!milestoneItemInPlan)
            {
                throw NotFound(
                    "POA&M milestone was not found in the selected plan.");
            }
        }
    }

    private static async Task ValidateTargetAsync(
        TenantDbContext db,
        AssessmentPoamPlan plan,
        string linkType,
        Guid targetId,
        Guid? targetVersionId,
        CancellationToken cancellationToken)
    {
        if (linkType ==
            PoamEvidenceLinkTypes.AssessmentNode)
        {
            var exists =
                await db
                    .Set<AssessmentFrameworkNode>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id == targetId &&
                            x.AssessmentId ==
                                plan.AssessmentId,
                        cancellationToken);

            if (!exists)
            {
                throw NotFound(
                    "Assessment-node evidence target was not found in the plan assessment.");
            }

            return;
        }

        if (linkType ==
            PoamEvidenceLinkTypes.Finding)
        {
            var exists =
                await db
                    .Set<AssessmentFinding>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id == targetId &&
                            x.AssessmentId ==
                                plan.AssessmentId,
                        cancellationToken);

            if (!exists)
            {
                throw NotFound(
                    "Finding evidence target was not found in the plan assessment.");
            }

            return;
        }

        if (!targetVersionId.HasValue)
        {
            throw Validation(
                "Versioned POA&M evidence requires TargetVersionId.");
        }

        /*
         * Artifact/document version links are deliberately
         * stored as exact version identifiers. Their tenant
         * database is already the target-organization boundary.
         * Their owning assessment/document scope is validated
         * by the existing artifact/document registries before
         * these identifiers are exposed for selection.
         */
        if (linkType is
            PoamEvidenceLinkTypes.ArtifactVersion or
            PoamEvidenceLinkTypes.ManagedDocumentVersion)
        {
            return;
        }

        throw Validation(
            $"Unsupported POA&M evidence target type '{linkType}'.");
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw new PoamTenantException(
                StatusCodes.Status401Unauthorized,
                "An active security context is required.");
        }

        if (current.TargetOrganizationId !=
            organizationId)
        {
            throw Forbidden(
                "The requested organization does not match the active target organization.");
        }

        return current;
    }

    private static async Task<AssessmentPoamPlan>
        RequirePlanAsync(
            TenantDbContext db,
            Guid planId,
            CancellationToken cancellationToken) =>
        await db
            .Set<AssessmentPoamPlan>()
            .SingleOrDefaultAsync(
                x => x.Id == planId,
                cancellationToken) ??
        throw NotFound(
            "POA&M plan was not found.");

    private static async Task RequireMutableAssessmentAsync(
        TenantDbContext db,
        Guid assessmentId,
        CancellationToken cancellationToken)
    {
        var assessment =
            await db.Set<Assessment>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken) ??
            throw NotFound(
                "Assessment was not found.");

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "Finalized assessments are immutable.");
        }
    }

    private static void RequireMutablePlan(
        AssessmentPoamPlan plan)
    {
        if (plan.IsArchived ||
            plan.Status is
                PoamPlanStates.Closed or
                PoamPlanStates.Expired or
                PoamPlanStates.Cancelled)
        {
            throw Conflict(
                "The POA&M plan is immutable.");
        }
    }

    private static void RequireConcurrency(
        Guid actual,
        Guid expected)
    {
        if (expected == Guid.Empty ||
            actual != expected)
        {
            throw Conflict(
                "The POA&M record has changed since it was loaded.");
        }
    }

    private static void TouchPlan(
        AssessmentPoamPlan plan,
        Guid userId)
    {
        plan.UpdatedByUserId =
            userId;

        plan.UpdatedAtUtc =
            DateTime.UtcNow;

        plan.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static void AddHistory(
        TenantDbContext db,
        AssessmentPoamPlan plan,
        ActiveSecurityContext current,
        Guid targetOrganizationId,
        string entityType,
        Guid entityId,
        string action,
        object snapshot)
    {
        db.Set<AssessmentPoamHistory>()
            .Add(
                new AssessmentPoamHistory
                {
                    PlanId =
                        plan.Id,

                    EntityType =
                        entityType,

                    EntityId =
                        entityId,

                    Action =
                        action,

                    SnapshotJson =
                        JsonSerializer.Serialize(
                            snapshot),

                    ActorUserId =
                        current.UserId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        current.AccessPath.ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    CreatedAtUtc =
                        DateTime.UtcNow
                });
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
        catch (DbUpdateConcurrencyException exception)
        {
            throw new PoamTenantException(
                StatusCodes.Status409Conflict,
                "The POA&M record changed concurrently.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new PoamTenantException(
                StatusCodes.Status409Conflict,
                "The POA&M operation violated a persistence constraint.",
                exception);
        }
    }

    private static string RequireText(
        string? value,
        string fieldName,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Validation(
                $"{fieldName} is required.");
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw Validation(
                $"{fieldName} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? OptionalText(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw Validation(
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static PoamTenantException Forbidden(
        string message) =>
        new(
            StatusCodes.Status403Forbidden,
            message);

    private static PoamTenantException NotFound(
        string message) =>
        new(
            StatusCodes.Status404NotFound,
            message);

    private static PoamTenantException Conflict(
        string message) =>
        new(
            StatusCodes.Status409Conflict,
            message);

    private static PoamTenantException Validation(
        string message) =>
        new(
            StatusCodes.Status400BadRequest,
            message);
}