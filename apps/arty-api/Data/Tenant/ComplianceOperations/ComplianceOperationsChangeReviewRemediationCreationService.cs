using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

/*
 * STEP240OBR34EB_CANONICAL_REMEDIATION_CREATION
 *
 * Change Review remediation creation is orchestration only.
 *
 * This service does not introduce a Compliance Operations Task,
 * Finding or POA&M persistence model.
 *
 * Canonical mutation authority remains:
 *
 *   Task
 *     -> WorkManagementTenantService
 *
 *   Finding
 *     -> FindingTenantService
 *
 *   POA&M
 *     -> PoamTenantService
 *
 * A Change Review is Organization scoped. Canonical Finding and
 * POA&M human-authoring contracts remain Assessment scoped, so
 * those creation paths require an existing Assessment supplied by
 * the caller. This service must never manufacture an Assessment
 * merely to satisfy remediation creation.
 *
 * Creation and decline are wrapped by one target-database
 * transaction when the provider is relational. The Change Review
 * is linked only after canonical creation succeeds.
 */
public sealed record
    ComplianceOperationsChangeReviewTaskCreationInput(
        string Title,
        string? Description,
        string? Priority,
        Guid? OwnerUserId,
        Guid? OwnerResourceRoleDefinitionId,
        DateTime? StartAtUtc,
        DateTime? DueAtUtc);

public sealed record
    ComplianceOperationsChangeReviewFindingCreationInput(
        Guid AssessmentId,
        string Title,
        string Statement,
        string? FindingTypeKey = null,
        string? Impact = null,
        string? Recommendation = null,
        string? SeverityKey = null);

public sealed record
    ComplianceOperationsChangeReviewPoamCreationInput(
        Guid AssessmentId,
        string Title,
        string Deficiency,
        string RemediationPlan,
        Guid? ResponsibleUserId = null,
        string? ResponsibleParty = null,
        DateTime? TargetCompletionDateUtc = null);

public sealed record
    CreateAndDeclineComplianceChangeReviewRemediationCommand(
        Guid TargetOrganizationId,
        Guid ChangeReviewId,
        Guid ExpectedConcurrencyToken,
        string Reason,
        string RemediationKind,
        ComplianceOperationsChangeReviewTaskCreationInput?
            Task = null,
        ComplianceOperationsChangeReviewFindingCreationInput?
            Finding = null,
        ComplianceOperationsChangeReviewPoamCreationInput?
            Poam = null);

public sealed record
    ComplianceOperationsChangeReviewRemediationCreationResult(
        ComplianceChangeReviewLifecycleResult Review,
        string LinkedWorkKind,
        Guid LinkedWorkId,
        string Reference,
        Guid? AssessmentId);

public sealed class
    ComplianceOperationsChangeReviewRemediationCreationService
{
    private sealed record AuthorizedCreationContext(
        ActiveSecurityContext Current,
        ComplianceChangeReview Review);

    private sealed record CreatedRemediation(
        string Kind,
        Guid Id,
        string Reference,
        Guid? AssessmentId);

    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly
        ComplianceOperationsChangeReviewLifecycleService
        _lifecycleService;

    private readonly WorkManagementTenantService
        _workManagementService;

    private readonly FindingTenantService
        _findingService;

    private readonly PoamTenantService
        _poamService;

    public ComplianceOperationsChangeReviewRemediationCreationService(
        ICurrentSecurityContext securityContext,
        ComplianceOperationsChangeReviewLifecycleService
            lifecycleService,
        WorkManagementTenantService
            workManagementService,
        FindingTenantService
            findingService,
        PoamTenantService
            poamService)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));

        _lifecycleService =
            lifecycleService ??
            throw new ArgumentNullException(
                nameof(lifecycleService));

        _workManagementService =
            workManagementService ??
            throw new ArgumentNullException(
                nameof(workManagementService));

        _findingService =
            findingService ??
            throw new ArgumentNullException(
                nameof(findingService));

        _poamService =
            poamService ??
            throw new ArgumentNullException(
                nameof(poamService));
    }

    public async Task<
        ComplianceOperationsChangeReviewRemediationCreationResult>
        CreateAndDeclineAsync(
            TenantDbContext db,
            CreateAndDeclineComplianceChangeReviewRemediationCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        if (
            command.TargetOrganizationId ==
                Guid.Empty ||
            command.ChangeReviewId ==
                Guid.Empty ||
            command.ExpectedConcurrencyToken ==
                Guid.Empty)
        {
            throw Validation(
                "change-review.remediation-create.identity-invalid",
                "Valid target, Change Review and concurrency identifiers are required.");
        }

        var kind =
            NormalizeKind(
                command.RemediationKind);

        var authorized =
            await RequireCreationAuthorityAsync(
                db,
                command,
                kind,
                cancellationToken);

        ValidateInputShape(
            command,
            kind);

        IDbContextTransaction? transaction =
            null;

        if (db.Database.IsRelational())
        {
            transaction =
                await db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var created =
                kind switch
                {
                    ComplianceOperationsLinkedWorkKinds.Task =>
                        await CreateTaskAsync(
                            db,
                            command.TargetOrganizationId,
                            authorized,
                            command.Task!,
                            cancellationToken),

                    ComplianceOperationsLinkedWorkKinds.Finding =>
                        await CreateFindingAsync(
                            db,
                            command.TargetOrganizationId,
                            authorized,
                            command.Finding!,
                            cancellationToken),

                    ComplianceOperationsLinkedWorkKinds.Poam =>
                        await CreatePoamAsync(
                            db,
                            command.TargetOrganizationId,
                            authorized,
                            command.Poam!,
                            cancellationToken),

                    _ =>
                        throw Validation(
                            "change-review.remediation-create.kind-invalid",
                            "Unsupported remediation kind.")
                };

            /*
             * Lifecycle authority remains canonical.
             *
             * DeclineAsync performs a second fail-closed authorization
             * pass, validates the newly created remediation as open,
             * links it to the Change Review, writes Change Review
             * history and withdraws outstanding notifications.
             */
            var declined =
                await _lifecycleService
                    .DeclineAsync(
                        db,
                        new DeclineComplianceChangeReviewCommand(
                            command.TargetOrganizationId,
                            command.ChangeReviewId,
                            command.ExpectedConcurrencyToken,
                            command.Reason,
                            created.Kind,
                            created.Id),
                        cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return new(
                declined,
                created.Kind,
                created.Id,
                created.Reference,
                created.AssessmentId);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(
                    cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private async Task<AuthorizedCreationContext>
        RequireCreationAuthorityAsync(
            TenantDbContext db,
            CreateAndDeclineComplianceChangeReviewRemediationCommand
                command,
            string kind,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status401Unauthorized,
                    "change-review.security.context-missing",
                    "An active security context is required.");

        if (
            current.TargetOrganizationId !=
            command.TargetOrganizationId)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "change-review.security.target-mismatch",
                    "The Change Review target is not available in the active security context.");
        }

        var review =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.ChangeReviewId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "change-review.not-found",
                    "The Change Review was not found.");

        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    current.Permissions,
                    P.ChangeReviews.Decline,
                    review.CategoryKey))
        {
            throw Forbidden(
                "change-review.security.subject-denied",
                "The active security context is not authorized to decline Change Reviews for this subject area.");
        }

        if (
            !string.Equals(
                review.Status,
                ComplianceOperationsChangeReviewStatuses
                    .Pending,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "change-review.decision.invalid-state",
                "Only a pending Change Review can receive a decline decision.");
        }

        if (
            review.ConcurrencyToken !=
            command.ExpectedConcurrencyToken)
        {
            throw Conflict(
                "change-review.concurrency.stale",
                "The Change Review changed since it was loaded. Reload before retrying.");
        }

        switch (kind)
        {
            case ComplianceOperationsLinkedWorkKinds.Task:
                RequirePermission(
                    current,
                    ArtyPermissions.Work.Create,
                    "change-review.remediation-create.task-create-denied",
                    "Creating a Task requires Work Create permission.");

                RequirePermission(
                    current,
                    ArtyPermissions.Work.View,
                    "change-review.remediation-create.task-view-denied",
                    "Linking the created Task requires Work View permission.");

                break;

            case ComplianceOperationsLinkedWorkKinds.Finding:
                RequirePermission(
                    current,
                    ArtyPermissions.Finding.Create,
                    "change-review.remediation-create.finding-create-denied",
                    "Creating a Finding requires Finding Create permission.");

                RequirePermission(
                    current,
                    ArtyPermissions.Finding.View,
                    "change-review.remediation-create.finding-view-denied",
                    "Linking the created Finding requires Finding View permission.");

                break;

            case ComplianceOperationsLinkedWorkKinds.Poam:
                RequirePermission(
                    current,
                    ArtyPermissions.Poam.Create,
                    "change-review.remediation-create.poam-create-denied",
                    "Creating a POA&M requires POA&M Create permission.");

                RequirePermission(
                    current,
                    ArtyPermissions.Poam.Manage,
                    "change-review.remediation-create.poam-manage-denied",
                    "Creating the POA&M remediation item requires POA&M Manage permission.");

                RequirePermission(
                    current,
                    ArtyPermissions.Poam.View,
                    "change-review.remediation-create.poam-view-denied",
                    "Linking the created POA&M requires POA&M View permission.");

                break;

            default:
                throw Validation(
                    "change-review.remediation-create.kind-invalid",
                    "Unsupported remediation kind.");
        }

        return new(
            current,
            review);
    }

    private async Task<CreatedRemediation>
        CreateTaskAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            AuthorizedCreationContext authorized,
            ComplianceOperationsChangeReviewTaskCreationInput
                input,
            CancellationToken cancellationToken)
    {
        try
        {
            /*
             * WorkItemKey is intentionally blank.
             * WorkManagementTenantService owns allocation of the
             * target-scoped TASK friendly identifier.
             *
             * AssessmentId remains null because the Change Review
             * itself is Organization scoped.
             */
            var created =
                await _workManagementService
                    .CreateWorkItemAsync(
                        db,
                        targetOrganizationId,
                        new CreateWorkItemRequest(
                            AssessmentId:
                                null,
                            WorkItemKey:
                                string.Empty,
                            Title:
                                input.Title,
                            Description:
                                input.Description,
                            Priority:
                                string.IsNullOrWhiteSpace(
                                    input.Priority)
                                    ? WorkItemPriorities.Normal
                                    : input.Priority,
                            OwnerUserId:
                                input.OwnerUserId,
                            OwnerResourceRoleDefinitionId:
                                input
                                    .OwnerResourceRoleDefinitionId,
                            StartAtUtc:
                                input.StartAtUtc,
                            DueAtUtc:
                                input.DueAtUtc),
                        cancellationToken);

            return new(
                ComplianceOperationsLinkedWorkKinds.Task,
                created.WorkItemId,
                created.WorkItemKey,
                created.AssessmentId);
        }
        catch (WorkManagementTenantException exception)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    exception.StatusCode,
                    "change-review.remediation-create.task-failed",
                    exception.Message);
        }
    }

    private async Task<CreatedRemediation>
        CreateFindingAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            AuthorizedCreationContext authorized,
            ComplianceOperationsChangeReviewFindingCreationInput
                input,
            CancellationToken cancellationToken)
    {
        var assessmentId =
            RequireAssessmentScope(
                authorized.Current,
                input.AssessmentId,
                ComplianceOperationsLinkedWorkKinds.Finding);

        try
        {
            /*
             * Human Finding creation stays on FindingTenantService.
             * ReferenceCode is null so the canonical target friendly
             * number allocator owns the Finding identifier.
             *
             * The Change Review creates an Assessment-wide Finding;
             * it does not invent an Objective association.
             */
            var created =
                await _findingService
                    .CreateAsync(
                        db,
                        targetOrganizationId,
                        new CreateAssessmentFindingRequest(
                            assessmentId,
                            AssessmentFrameworkNodeId:
                                null,
                            ReferenceCode:
                                null,
                            FindingTypeKey:
                                string.IsNullOrWhiteSpace(
                                    input.FindingTypeKey)
                                    ? FindingTypeKeys.Gap
                                    : input.FindingTypeKey,
                            Title:
                                input.Title,
                            Statement:
                                input.Statement,
                            Impact:
                                input.Impact,
                            Recommendation:
                                input.Recommendation,
                            SeverityKey:
                                input.SeverityKey,
                            SourceType:
                                "ComplianceChangeReview",
                            SourceReference:
                                authorized
                                    .Review
                                    .FriendlyNumber),
                        cancellationToken);

            return new(
                ComplianceOperationsLinkedWorkKinds.Finding,
                created.FindingId,
                created.ReferenceCode,
                assessmentId);
        }
        catch (FindingTenantException exception)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    exception.StatusCode,
                    "change-review.remediation-create.finding-failed",
                    exception.Message);
        }
    }

    private async Task<CreatedRemediation>
        CreatePoamAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            AuthorizedCreationContext authorized,
            ComplianceOperationsChangeReviewPoamCreationInput
                input,
            CancellationToken cancellationToken)
    {
        var assessmentId =
            RequireAssessmentScope(
                authorized.Current,
                input.AssessmentId,
                ComplianceOperationsLinkedWorkKinds.Poam);

        try
        {
            /*
             * A POA&M remains Assessment scoped.
             *
             * Create a real canonical remediation plan rather than
             * manufacturing a Compliance Operations POA&M object.
             * PlanKey is null so PoamTenantService allocates the
             * target-scoped POAM friendly identifier.
             */
            var plan =
                await _poamService
                    .CreatePlanAsync(
                        db,
                        targetOrganizationId,
                        new CreatePoamPlanRequest(
                            assessmentId,
                            PlanKey:
                                null,
                            PurposeKey:
                                PoamPurposeKeys.Remediation,
                            Title:
                                input.Title),
                        cancellationToken);

            /*
             * The Change Review links to the canonical POA&M item,
             * because existing Change Review lifecycle validation and
             * closeout semantics operate on AssessmentPoamItem.
             */
            var item =
                await _poamService
                    .CreateItemAsync(
                        db,
                        targetOrganizationId,
                        plan.PlanId,
                        new CreatePoamItemRequest(
                            plan.ConcurrencyToken,
                            FindingId:
                                null,
                            AssessmentFrameworkNodeId:
                                null,
                            RequirementStableKey:
                                null,
                            Title:
                                input.Title,
                            Deficiency:
                                input.Deficiency,
                            RemediationPlan:
                                input.RemediationPlan,
                            ResponsibleUserId:
                                input.ResponsibleUserId,
                            ResponsibleParty:
                                input.ResponsibleParty,
                            TargetCompletionDateUtc:
                                input
                                    .TargetCompletionDateUtc,
                            SortOrder:
                                0),
                        cancellationToken);

            return new(
                ComplianceOperationsLinkedWorkKinds.Poam,
                item.ItemId,
                plan.PlanKey,
                assessmentId);
        }
        catch (PoamTenantException exception)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    exception.StatusCode,
                    "change-review.remediation-create.poam-failed",
                    exception.Message);
        }
    }

    private static void ValidateInputShape(
        CreateAndDeclineComplianceChangeReviewRemediationCommand
            command,
        string kind)
    {
        var valid =
            kind switch
            {
                ComplianceOperationsLinkedWorkKinds.Task =>
                    command.Task is not null &&
                    command.Finding is null &&
                    command.Poam is null,

                ComplianceOperationsLinkedWorkKinds.Finding =>
                    command.Task is null &&
                    command.Finding is not null &&
                    command.Poam is null,

                ComplianceOperationsLinkedWorkKinds.Poam =>
                    command.Task is null &&
                    command.Finding is null &&
                    command.Poam is not null,

                _ =>
                    false
            };

        if (!valid)
        {
            throw Validation(
                "change-review.remediation-create.input-invalid",
                "Exactly one remediation creation payload matching the selected remediation kind is required.");
        }
    }

    private static Guid RequireAssessmentScope(
        ActiveSecurityContext current,
        Guid assessmentId,
        string remediationKind)
    {
        if (assessmentId == Guid.Empty)
        {
            throw Validation(
                "change-review.remediation-create.assessment-required",
                $"{remediationKind} creation requires an existing Assessment.");
        }

        /*
         * Preserve assessment-scoped delegated authority.
         * A context already narrowed to an Assessment must never use
         * Change Review remediation creation to escape that boundary.
         */
        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw Forbidden(
                "change-review.remediation-create.assessment-scope-denied",
                "The selected Assessment is outside the active security context.");
        }

        return assessmentId;
    }

    private static void RequirePermission(
        ActiveSecurityContext current,
        string permission,
        string code,
        string message)
    {
        if (
            current.Permissions.Contains(
                permission,
                StringComparer.Ordinal))
        {
            return;
        }

        throw Forbidden(
            code,
            message);
    }

    private static string NormalizeKind(
        string? value)
    {
        var normalized =
            value?.Trim();

        if (
            string.Equals(
                normalized,
                ComplianceOperationsLinkedWorkKinds.Task,
                StringComparison.OrdinalIgnoreCase))
        {
            return
                ComplianceOperationsLinkedWorkKinds.Task;
        }

        if (
            string.Equals(
                normalized,
                ComplianceOperationsLinkedWorkKinds.Finding,
                StringComparison.OrdinalIgnoreCase))
        {
            return
                ComplianceOperationsLinkedWorkKinds.Finding;
        }

        if (
            string.Equals(
                normalized,
                ComplianceOperationsLinkedWorkKinds.Poam,
                StringComparison.OrdinalIgnoreCase))
        {
            return
                ComplianceOperationsLinkedWorkKinds.Poam;
        }

        throw Validation(
            "change-review.remediation-create.kind-invalid",
            "Remediation kind must be Task, Finding or POAM.");
    }

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);
}