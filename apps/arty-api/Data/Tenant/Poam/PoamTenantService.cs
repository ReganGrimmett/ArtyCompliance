using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.ComplianceOperations;using Arty.Api.Data.Tenant.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Poam;

public sealed class PoamTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public PoamTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext;
    }

    public async Task<IReadOnlyList<AssessmentPoamPlan>>
        ListPlansAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            bool includeArchived = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireAssessmentAsync(
            db,
            assessmentId,
            requireMutable: false,
            cancellationToken);

        var query =
            db.Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId);

        if (!includeArchived)
        {
            query =
                query.Where(
                    x => !x.IsArchived);
        }

        return await query
            .OrderBy(x => x.PlanKey)
            .ThenBy(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<AssessmentPoamPlan?>
        GetPlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        return await db
            .Set<AssessmentPoamPlan>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == planId,
                cancellationToken);
    }

    public async Task<PoamPlanResult>
        CreatePlanAsync(
            TenantDbContext db,
            Guid organizationId,
            CreatePoamPlanRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            request.AssessmentId,
            requireMutable: true,
            cancellationToken);

        var purposeKey =
            RequireText(
                request.PurposeKey,
                nameof(request.PurposeKey),
                100);

        var complianceLevelKey =
            OptionalText(
                request.ComplianceLevelKey,
                100);

        if (purposeKey ==
                PoamPurposeKeys.CmmcConditional &&
            complianceLevelKey ==
                CmmcPoamLevels.Level1)
        {
            throw Validation(
                "CMMC Level 1 does not permit a Conditional-status POA&M.");
        }

        if (purposeKey ==
                PoamPurposeKeys.CmmcConditional &&
            complianceLevelKey is null)
        {
            throw Validation(
                "A CMMC Conditional-status POA&M requires ComplianceLevelKey.");
        }
        var assessmentTrackKey =
            OptionalText(
                request.AssessmentTrackKey,
                100);

        if (purposeKey ==
                PoamPurposeKeys.CmmcConditional &&
            assessmentTrackKey is null)
        {
            throw Validation(
                "A CMMC Conditional-status POA&M requires AssessmentTrackKey.");
        }

        if (purposeKey ==
                PoamPurposeKeys.CmmcConditional)
        {
            var validTrack =
                complianceLevelKey switch
                {
                    CmmcPoamLevels.Level2 =>
                        assessmentTrackKey is
                            CmmcAssessmentTrackKeys.Level2Self or
                            CmmcAssessmentTrackKeys.Level2Certification,

                    CmmcPoamLevels.Level3 =>
                        assessmentTrackKey ==
                            CmmcAssessmentTrackKeys.Level3Certification,

                    _ => false
                };

            if (!validTrack)
            {
                throw Validation(
                    "AssessmentTrackKey is not valid for the selected CMMC level.");
            }
        }

        var planKey =
            OptionalText(
                request.PlanKey,
                100);

        if (planKey is null)
        {
            planKey =
                await TargetFriendlyNumberAllocator
                    .AllocateAsync(
                        db,
                        TargetFriendlyNumberPrefixes.Poam,
                        cancellationToken);
        }

        var duplicate =
            await db
                .Set<AssessmentPoamPlan>()
                .AnyAsync(
                    x =>
                        x.PlanKey ==
                            planKey,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                $"POA&M plan key '{planKey}' already exists for this target.");
        }

        DateTime? conditionalStatusDateUtc =
            request.ConditionalStatusDateUtc?
                .ToUniversalTime();

        DateTime? closeoutDueAtUtc =
            conditionalStatusDateUtc.HasValue &&
            purposeKey ==
                PoamPurposeKeys.CmmcConditional
                ? CmmcPoamRules
                    .CalculateCloseoutDueAtUtc(
                        conditionalStatusDateUtc.Value)
                : null;

        var now =
            DateTime.UtcNow;

        var plan =
            new AssessmentPoamPlan
            {
                AssessmentId =
                    request.AssessmentId,

                PlanKey =
                    planKey,

                PurposeKey =
                    purposeKey,

                Title =
                    RequireText(
                        request.Title,
                        nameof(request.Title),
                        500),

                Status =
                    PoamPlanStates.Draft,

                ComplianceLevelKey =
                    complianceLevelKey,

                AssessmentTrackKey =
                    assessmentTrackKey,

                PolicyProfile =
                    purposeKey ==
                        PoamPurposeKeys.CmmcConditional
                        ? CmmcPoamPolicyProfiles
                            .Cfr32Part170V1
                        : null,

                PolicySnapshotJson =
                    purposeKey ==
                        PoamPurposeKeys.CmmcConditional
                        ? JsonSerializer.Serialize(
                            new
                            {
                                Profile =
                                    CmmcPoamPolicyProfiles
                                        .Cfr32Part170V1,

                                Level2MinimumConditionalScore =
                                    CmmcPoamRules
                                        .Level2MinimumConditionalScore,

                                CloseoutDays =
                                    CmmcPoamRules
                                        .CloseoutDays,

                                Level2ProhibitedRequirements =
                                    CmmcPoamRules
                                        .Level2ProhibitedRequirements
                                        .OrderBy(x => x),

                                Level3ProhibitedRequirements =
                                    CmmcPoamRules
                                        .Level3ProhibitedRequirements
                                        .OrderBy(x => x)
                            })
                        : null,

                ConditionalStatusDateUtc =
                    conditionalStatusDateUtc,

                CloseoutDueAtUtc =
                    closeoutDueAtUtc,

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentPoamPlan>()
            .Add(plan);

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Plan",
            plan.Id,
            "Created",
            Snapshot(plan),
            new
            {
                plan.PurposeKey,
                plan.ComplianceLevelKey
            });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(plan);
    }

    public async Task<PoamPlanResult>
        UpdatePlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            UpdatePoamPlanRequest request,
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

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            plan.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireMutablePlan(plan);

        plan.Title =
            RequireText(
                request.Title,
                nameof(request.Title),
                500);

        plan.UpdatedByUserId =
            current.UserId;

        plan.UpdatedAtUtc =
            DateTime.UtcNow;

        plan.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Plan",
            plan.Id,
            "Updated",
            Snapshot(plan),
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(plan);
    }

    public async Task<PoamPlanResult>
        TransitionPlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            TransitionPoamPlanRequest request,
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

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            plan.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (plan.IsArchived)
        {
            throw Conflict(
                "Archived POA&M plans cannot transition.");
        }

        var toState =
            RequireText(
                request.ToState,
                nameof(request.ToState),
                50);

        if (toState ==
            PoamPlanStates.Closed)
        {
            throw Conflict(
                "POA&M closure must be performed through closeout validation.");
        }

        var fromState =
            plan.Status;

        if (!PoamLifecycleRules
                .CanTransitionPlan(
                    fromState,
                    toState))
        {
            throw Conflict(
                $"POA&M plan cannot transition from '{fromState}' to '{toState}'.");
        }

        if (toState ==
                PoamPlanStates.ReadyForCloseout)
        {
            var incompleteItems =
                await db
                    .Set<AssessmentPoamItem>()
                    .AnyAsync(
                        x =>
                            x.PlanId ==
                                plan.Id &&
                            !x.IsArchived &&
                            x.Status !=
                                PoamItemStates.Closed,
                        cancellationToken);

            if (incompleteItems)
            {
                throw Conflict(
                    "All active POA&M items must be closed before the plan can enter closeout.");
            }
        }

        var now =
            DateTime.UtcNow;

        plan.Status =
            toState;

        plan.UpdatedByUserId =
            current.UserId;

        plan.UpdatedAtUtc =
            now;

        if (toState ==
            PoamPlanStates.Closed)
        {
            plan.ClosedByUserId =
                current.UserId;

            plan.ClosedAtUtc =
                now;
        }

        plan.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Plan",
            plan.Id,
            "LifecycleTransition",
            Snapshot(plan),
            new
            {
                FromState = fromState,
                ToState = toState,
                Comment =
                    OptionalText(
                        request.Comment,
                        2000)
            });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(plan);
    }

    public async Task<PoamPlanResult>
        ArchivePlanAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            ArchivePoamPlanRequest request,
            bool restore,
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

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            plan.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (restore && !plan.IsArchived)
        {
            throw Conflict(
                "POA&M plan is not archived.");
        }

        if (!restore && plan.IsArchived)
        {
            throw Conflict(
                "POA&M plan is already archived.");
        }

        plan.IsArchived =
            !restore;

        plan.ArchivedByUserId =
            restore
                ? null
                : current.UserId;

        plan.ArchivedAtUtc =
            restore
                ? null
                : DateTime.UtcNow;

        plan.UpdatedByUserId =
            current.UserId;

        plan.UpdatedAtUtc =
            DateTime.UtcNow;

        plan.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Plan",
            plan.Id,
            restore
                ? "Restored"
                : "Archived",
            Snapshot(plan),
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(plan);
    }

    public async Task<IReadOnlyList<AssessmentPoamItem>>
        ListItemsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            bool includeArchived = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                planId,
                cancellationToken);

        var query =
            db.Set<AssessmentPoamItem>()
                .AsNoTracking()
                .Where(
                    x => x.PlanId == plan.Id);

        if (!includeArchived)
        {
            query =
                query.Where(
                    x => !x.IsArchived);
        }

        return await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<PoamItemResult>
        CreateItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid planId,
            CreatePoamItemRequest request,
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

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            plan.ConcurrencyToken,
            request.ExpectedPlanConcurrencyToken);

        RequireMutablePlan(plan);

        await ValidateItemReferencesAsync(
            db,
            plan,
            request.FindingId,
            request.AssessmentFrameworkNodeId,
            cancellationToken);

        var now =
            DateTime.UtcNow;

        var item =
            new AssessmentPoamItem
            {
                PlanId =
                    plan.Id,

                FindingId =
                    request.FindingId,

                AssessmentFrameworkNodeId =
                    request.AssessmentFrameworkNodeId,

                RequirementStableKey =
                    OptionalText(
                        request.RequirementStableKey,
                        200),

                Title =
                    RequireText(
                        request.Title,
                        nameof(request.Title),
                        500),

                Deficiency =
                    RequireText(
                        request.Deficiency,
                        nameof(request.Deficiency),
                        8000),

                RemediationPlan =
                    RequireText(
                        request.RemediationPlan,
                        nameof(request.RemediationPlan),
                        8000),

                Status =
                    PoamItemStates.Open,

                EligibilityState =
                    PoamEligibilityStates.NotEvaluated,

                ResponsibleUserId =
                    request.ResponsibleUserId,

                ResponsibleParty =
                    OptionalText(
                        request.ResponsibleParty,
                        500),

                TargetCompletionDateUtc =
                    request.TargetCompletionDateUtc?
                        .ToUniversalTime(),

                SortOrder =
                    request.SortOrder,

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentPoamItem>()
            .Add(item);

        plan.UpdatedByUserId =
            current.UserId;

        plan.UpdatedAtUtc =
            now;

        plan.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Item",
            item.Id,
            "Created",
            Snapshot(item),
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<PoamItemResult>
        UpdateItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            UpdatePoamItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireItemAsync(
                db,
                itemId,
                cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                item.PlanId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireMutablePlan(plan);

        if (item.IsArchived)
        {
            throw Conflict(
                "Archived POA&M items are immutable.");
        }

        item.Title =
            RequireText(
                request.Title,
                nameof(request.Title),
                500);

        item.Deficiency =
            RequireText(
                request.Deficiency,
                nameof(request.Deficiency),
                8000);

        item.RemediationPlan =
            RequireText(
                request.RemediationPlan,
                nameof(request.RemediationPlan),
                8000);

        item.ResponsibleUserId =
            request.ResponsibleUserId;

        item.ResponsibleParty =
            OptionalText(
                request.ResponsibleParty,
                500);

        item.TargetCompletionDateUtc =
            request.TargetCompletionDateUtc?
                .ToUniversalTime();

        item.SortOrder =
            request.SortOrder;

        item.UpdatedByUserId =
            current.UserId;

        item.UpdatedAtUtc =
            DateTime.UtcNow;

        item.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Item",
            item.Id,
            "Updated",
            Snapshot(item),
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<PoamItemResult>
        TransitionItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            TransitionPoamItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireItemAsync(
                db,
                itemId,
                cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                item.PlanId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireMutablePlan(plan);

        if (item.IsArchived)
        {
            throw Conflict(
                "Archived POA&M items cannot transition.");
        }

        var toState =
            RequireText(
                request.ToState,
                nameof(request.ToState),
                50);

        var fromState =
            item.Status;

        if (!PoamLifecycleRules
                .CanTransitionItem(
                    fromState,
                    toState))
        {
            throw Conflict(
                $"POA&M item cannot transition from '{fromState}' to '{toState}'.");
        }

        if (toState ==
                PoamItemStates.Closed)
        {
            var incompleteMilestones =
                await db
                    .Set<AssessmentPoamMilestone>()
                    .AnyAsync(
                        x =>
                            x.PoamItemId ==
                                item.Id &&
                            x.Status !=
                                PoamMilestoneStates.Complete,
                        cancellationToken);

            if (incompleteMilestones)
            {
                throw Conflict(
                    "All POA&M milestones must be complete before the item can close.");
            }

            item.ActualCompletionDateUtc =
                DateTime.UtcNow;
        }
        else if (fromState ==
                     PoamItemStates.Closed)
        {
            item.ActualCompletionDateUtc =
                null;
        }

        item.Status =
            toState;

        item.UpdatedByUserId =
            current.UserId;

        item.UpdatedAtUtc =
            DateTime.UtcNow;

        item.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Item",
            item.Id,
            "LifecycleTransition",
            Snapshot(item),
            new
            {
                FromState = fromState,
                ToState = toState,
                Comment =
                    OptionalText(
                        request.Comment,
                        2000)
            });

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    /*
     * This is intentionally not mapped directly to
     * a public HTTP endpoint. The assessment scoring
     * orchestration layer supplies the trusted score
     * inputs and this service persists the resulting
     * immutable policy snapshot.
     */
    public async Task<PoamItemResult>
        EvaluateCmmcEligibilityAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            EvaluateCmmcPoamItemEligibilityRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireItemAsync(
                db,
                itemId,
                cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                item.PlanId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (plan.PurposeKey !=
            PoamPurposeKeys.CmmcConditional)
        {
            throw Conflict(
                "Eligibility evaluation only applies to CMMC Conditional-status POA&M plans.");
        }

        var requirementKey =
            item.RequirementStableKey;

        if (string.IsNullOrWhiteSpace(
                requirementKey))
        {
            throw Validation(
                "CMMC eligibility evaluation requires RequirementStableKey.");
        }

        var determination =
            await ResolveDeterminationAsync(
                db,
                plan,
                item,
                cancellationToken);

        CmmcPoamEligibilityResult result =
            plan.ComplianceLevelKey switch
            {
                CmmcPoamLevels.Level1 =>
                    CmmcPoamRules.EvaluateLevel1(
                        determination),

                CmmcPoamLevels.Level2 =>
                    CmmcPoamRules.EvaluateLevel2(
                        request.Level2AssessmentScore ??
                            throw Validation(
                                "Level 2 eligibility requires the trusted assessment score."),
                        requirementKey,
                        determination,
                        request.DeductionPoints ??
                            throw Validation(
                                "Level 2 eligibility requires the requirement deduction points."),
                        request.EncryptionEmployedButNotFipsValidated),

                CmmcPoamLevels.Level3 =>
                    CmmcPoamRules.EvaluateLevel3(
                        request.Level3EnhancedRequirementScore ??
                            throw Validation(
                                "Level 3 eligibility requires the enhanced-requirement score."),
                        request.Level3TotalEnhancedRequirements ??
                            throw Validation(
                                "Level 3 eligibility requires the enhanced-requirement maximum."),
                        requirementKey,
                        determination),

                _ =>
                    throw Validation(
                        $"Unsupported CMMC compliance level '{plan.ComplianceLevelKey}'.")
            };

        item.EligibilityState =
            result.IsEligible
                ? PoamEligibilityStates.Eligible
                : PoamEligibilityStates.Ineligible;

        item.EligibilityReasonCode =
            result.ReasonCode;

        item.EligibilitySnapshotJson =
            JsonSerializer.Serialize(
                new
                {
                    result.PolicyProfile,
                    plan.ComplianceLevelKey,
                    RequirementKey =
                        requirementKey,
                    Determination =
                        determination,
                    Result =
                        result,
                    Inputs =
                        request
                });

        item.UpdatedByUserId =
            current.UserId;

        item.UpdatedAtUtc =
            DateTime.UtcNow;

        item.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Item",
            item.Id,
            "EligibilityEvaluated",
            Snapshot(item),
            result);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<AssessmentPoamMilestone>
        AddMilestoneAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid itemId,
            CreatePoamMilestoneRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireItemAsync(
                db,
                itemId,
                cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                item.PlanId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedItemConcurrencyToken);

        RequireMutablePlan(plan);

        if (item.IsArchived ||
            item.Status ==
                PoamItemStates.Closed)
        {
            throw Conflict(
                "Closed or archived POA&M items cannot receive new milestones.");
        }

        if (request.Sequence <= 0)
        {
            throw Validation(
                "Milestone sequence must be greater than zero.");
        }

        var duplicate =
            await db
                .Set<AssessmentPoamMilestone>()
                .AnyAsync(
                    x =>
                        x.PoamItemId ==
                            item.Id &&
                        x.Sequence ==
                            request.Sequence,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "Milestone sequence already exists for this POA&M item.");
        }

        var milestone =
            new AssessmentPoamMilestone
            {
                PoamItemId =
                    item.Id,

                Sequence =
                    request.Sequence,

                Title =
                    RequireText(
                        request.Title,
                        nameof(request.Title),
                        500),

                Description =
                    OptionalText(
                        request.Description,
                        4000),

                Status =
                    PoamMilestoneStates.Planned,

                DueAtUtc =
                    request.DueAtUtc?
                        .ToUniversalTime(),

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentPoamMilestone>()
            .Add(milestone);

        item.UpdatedByUserId =
            current.UserId;

        item.UpdatedAtUtc =
            DateTime.UtcNow;

        item.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Milestone",
            milestone.Id,
            "Created",
            Snapshot(milestone),
            new
            {
                item.Id
            });

        await SaveAsync(
            db,
            cancellationToken);

        return milestone;
    }

    public async Task<AssessmentPoamMilestone>
        TransitionMilestoneAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid milestoneId,
            TransitionPoamMilestoneRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var milestone =
            await db
                .Set<AssessmentPoamMilestone>()
                .SingleOrDefaultAsync(
                    x => x.Id == milestoneId,
                    cancellationToken) ??
            throw NotFound(
                "POA&M milestone was not found.");

        var item =
            await RequireItemAsync(
                db,
                milestone.PoamItemId,
                cancellationToken);

        var plan =
            await RequirePlanAsync(
                db,
                item.PlanId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            plan.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            milestone.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireMutablePlan(plan);

        var toState =
            RequireText(
                request.ToState,
                nameof(request.ToState),
                50);

        if (toState is not (
                PoamMilestoneStates.Planned or
                PoamMilestoneStates.InProgress or
                PoamMilestoneStates.Blocked or
                PoamMilestoneStates.Complete))
        {
            throw Validation(
                $"Unsupported milestone state '{toState}'.");
        }

        var fromState =
            milestone.Status;

        if (fromState == toState)
        {
            throw Conflict(
                "Milestone is already in the requested state.");
        }

        milestone.Status =
            toState;

        milestone.UpdatedByUserId =
            current.UserId;

        milestone.UpdatedAtUtc =
            DateTime.UtcNow;

        milestone.CompletedByUserId =
            toState ==
                PoamMilestoneStates.Complete
                ? current.UserId
                : null;

        milestone.CompletedAtUtc =
            toState ==
                PoamMilestoneStates.Complete
                ? DateTime.UtcNow
                : null;

        milestone.ConcurrencyToken =
            Guid.NewGuid();

        AddHistory(
            db,
            plan,
            current,
            organizationId,
            "Milestone",
            milestone.Id,
            "LifecycleTransition",
            Snapshot(milestone),
            new
            {
                FromState = fromState,
                ToState = toState,
                Comment =
                    OptionalText(
                        request.Comment,
                        2000)
            });

        await SaveAsync(
            db,
            cancellationToken);

        return milestone;
    }

    public async Task<IReadOnlyList<AssessmentPoamHistory>>
        GetHistoryAsync(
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
            .Set<AssessmentPoamHistory>()
            .AsNoTracking()
            .Where(x => x.PlanId == planId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    private static async Task<string>
        ResolveDeterminationAsync(
            TenantDbContext db,
            AssessmentPoamPlan plan,
            AssessmentPoamItem item,
            CancellationToken cancellationToken)
    {
        if (item.AssessmentFrameworkNodeId.HasValue)
        {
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
                        cancellationToken);

            if (node is null)
            {
                throw NotFound(
                    "Assessment framework node was not found.");
            }

            return node.Determination ??
                string.Empty;
        }

        if (item.FindingId.HasValue)
        {
            var finding =
                await db
                    .Set<AssessmentFinding>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                item.FindingId.Value &&
                            x.AssessmentId ==
                                plan.AssessmentId,
                        cancellationToken);

            if (finding is null)
            {
                throw NotFound(
                    "Finding was not found.");
            }

            return finding.DeterminationSnapshot ??
                string.Empty;
        }

        throw Validation(
            "CMMC eligibility evaluation requires a finding or assessment framework node reference.");
    }

    private static async Task ValidateItemReferencesAsync(
        TenantDbContext db,
        AssessmentPoamPlan plan,
        Guid? findingId,
        Guid? assessmentFrameworkNodeId,
        CancellationToken cancellationToken)
    {
        if (findingId.HasValue)
        {
            var findingExists =
                await db
                    .Set<AssessmentFinding>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                findingId.Value &&
                            x.AssessmentId ==
                                plan.AssessmentId,
                        cancellationToken);

            if (!findingExists)
            {
                throw NotFound(
                    "POA&M finding reference was not found in the plan assessment.");
            }
        }

        if (assessmentFrameworkNodeId.HasValue)
        {
            var nodeExists =
                await db
                    .Set<AssessmentFrameworkNode>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                assessmentFrameworkNodeId.Value &&
                            x.AssessmentId ==
                                plan.AssessmentId,
                        cancellationToken);

            if (!nodeExists)
            {
                throw NotFound(
                    "POA&M assessment node reference was not found in the plan assessment.");
            }
        }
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
            throw Unauthorized(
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

    private static async Task<Assessment>
        RequireAssessmentAsync(
            TenantDbContext db,
            Guid assessmentId,
            bool requireMutable,
            CancellationToken cancellationToken)
    {
        var assessment =
            await db
                .Set<Assessment>()
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            throw NotFound(
                "Assessment was not found.");
        }

        if (requireMutable &&
            assessment.IsFinalized)
        {
            throw Conflict(
                "Finalized assessments are immutable.");
        }

        return assessment;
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

    private static async Task<AssessmentPoamItem>
        RequireItemAsync(
            TenantDbContext db,
            Guid itemId,
            CancellationToken cancellationToken) =>
        await db
            .Set<AssessmentPoamItem>()
            .SingleOrDefaultAsync(
                x => x.Id == itemId,
                cancellationToken) ??
        throw NotFound(
            "POA&M item was not found.");

    private static void RequireMutablePlan(
        AssessmentPoamPlan plan)
    {
        if (plan.IsArchived)
        {
            throw Conflict(
                "Archived POA&M plans are immutable.");
        }

        if (plan.Status is
            PoamPlanStates.Closed or
            PoamPlanStates.Expired or
            PoamPlanStates.Cancelled)
        {
            throw Conflict(
                "Closed, expired, or cancelled POA&M plans are immutable.");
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

    private static void AddHistory(
        TenantDbContext db,
        AssessmentPoamPlan plan,
        ActiveSecurityContext current,
        Guid targetOrganizationId,
        string entityType,
        Guid entityId,
        string action,
        object snapshot,
        object? detail)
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

                    DetailJson =
                        detail is null
                            ? null
                            : JsonSerializer.Serialize(
                                detail),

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

    private static object Snapshot(
        AssessmentPoamPlan plan) =>
        new
        {
            plan.Id,
            plan.AssessmentId,
            plan.PlanKey,
            plan.PurposeKey,
            plan.Title,
            plan.Status,
            plan.ComplianceLevelKey,
            plan.AssessmentTrackKey,
            plan.PolicyProfile,
            plan.ConditionalStatusDateUtc,
            plan.CloseoutDueAtUtc,
            plan.ClosedAtUtc,
            plan.IsArchived,
            plan.ConcurrencyToken
        };

    private static object Snapshot(
        AssessmentPoamItem item) =>
        new
        {
            item.Id,
            item.PlanId,
            item.FindingId,
            item.AssessmentFrameworkNodeId,
            item.RequirementStableKey,
            item.Title,
            item.Status,
            item.EligibilityState,
            item.EligibilityReasonCode,
            item.TargetCompletionDateUtc,
            item.ActualCompletionDateUtc,
            item.IsArchived,
            item.ConcurrencyToken
        };

    private static object Snapshot(
        AssessmentPoamMilestone milestone) =>
        new
        {
            milestone.Id,
            milestone.PoamItemId,
            milestone.Sequence,
            milestone.Title,
            milestone.Status,
            milestone.DueAtUtc,
            milestone.CompletedAtUtc,
            milestone.ConcurrencyToken
        };

    private static PoamPlanResult ToResult(
        AssessmentPoamPlan plan) =>
        new(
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

    private static PoamItemResult ToResult(
        AssessmentPoamItem item) =>
        new(
            item.Id,
            item.PlanId,
            item.FindingId,
            item.AssessmentFrameworkNodeId,
            item.RequirementStableKey,
            item.Status,
            item.EligibilityState,
            item.EligibilityReasonCode,
            item.TargetCompletionDateUtc,
            item.IsArchived,
            item.ConcurrencyToken);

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

    private static PoamTenantException Unauthorized(
        string message) =>
        new(
            StatusCodes.Status401Unauthorized,
            message);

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

public sealed class PoamTenantException
    : Exception
{
    public PoamTenantException(
        int statusCode,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;
    }

    public PoamTenantException(
        int statusCode,
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;
    }

    public int StatusCode { get; }
}