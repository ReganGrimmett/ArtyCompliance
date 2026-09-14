using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.ComplianceOperations;using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.OperatingCalendar;
using Arty.Api.Data.Tenant.Poam;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.WorkManagement;

public sealed class WorkManagementTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly AssessmentSchedulingTenantService
        _assessmentScheduling;

    public WorkManagementTenantService(
        ICurrentSecurityContext securityContext)
        : this(
            securityContext,
            new AssessmentSchedulingTenantService(
                securityContext))
    {
    }

    public WorkManagementTenantService(
        ICurrentSecurityContext securityContext,
        AssessmentSchedulingTenantService
            assessmentScheduling)
    {
        _securityContext =
            securityContext;

        _assessmentScheduling =
            assessmentScheduling ??
            throw new ArgumentNullException(
                nameof(assessmentScheduling));
    }

    public async Task<IReadOnlyList<ResourceRoleDefinition>>
        ListResourceRolesAsync(
            TenantDbContext db,
            Guid organizationId,
            bool includeArchived = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        var query =
            db.Set<ResourceRoleDefinition>()
                .AsNoTracking()
                .AsQueryable();

        if (!includeArchived)
        {
            query =
                query.Where(
                    x => !x.IsArchived);
        }

        return await query
            .OrderBy(x => x.Name)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<ResourceRoleDefinition>
        CreateResourceRoleAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateResourceRoleRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var roleKey =
            RequireText(
                request.RoleKey,
                nameof(request.RoleKey),
                200);

        var duplicate =
            await db
                .Set<ResourceRoleDefinition>()
                .AnyAsync(
                    x =>
                        x.RoleKey ==
                        roleKey,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "Resource role key already exists.");
        }

        var role =
            new ResourceRoleDefinition
            {
                RoleKey =
                    roleKey,

                Name =
                    RequireText(
                        request.Name,
                        nameof(request.Name),
                        300),

                Description =
                    OptionalText(
                        request.Description,
                        4000),

                IsSystemDefined =
                    false,

                CreatedByUserId =
                    current.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ResourceRoleDefinition>()
            .Add(role);

        await SaveAsync(
            db,
            cancellationToken);

        return role;
    }

    public async Task<ResourceRoleDefinition>
        UpdateResourceRoleAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid roleId,
            UpdateResourceRoleRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var role =
            await RequireResourceRoleAsync(
                db,
                roleId,
                cancellationToken);

        RequireConcurrency(
            role.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (role.IsArchived)
        {
            throw Conflict(
                "Archived resource roles are immutable.");
        }

        role.Name =
            RequireText(
                request.Name,
                nameof(request.Name),
                300);

        role.Description =
            OptionalText(
                request.Description,
                4000);

        role.UpdatedByUserId =
            current.UserId;

        role.UpdatedAtUtc =
            DateTime.UtcNow;

        role.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            db,
            cancellationToken);

        return role;
    }

    public async Task<ResourceRoleDefinition>
        ArchiveResourceRoleAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid roleId,
            ArchiveResourceRoleRequest request,
            bool restore,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var role =
            await RequireResourceRoleAsync(
                db,
                roleId,
                cancellationToken);

        RequireConcurrency(
            role.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (restore && !role.IsArchived)
        {
            throw Conflict(
                "Resource role is not archived.");
        }

        if (!restore && role.IsArchived)
        {
            throw Conflict(
                "Resource role is already archived.");
        }

        if (!restore)
        {
            var activeAssignments =
                await db
                    .Set<AssessmentResourceAssignment>()
                    .AnyAsync(
                        x =>
                            x.ResourceRoleDefinitionId ==
                                role.Id &&
                            x.IsActive,
                        cancellationToken);

            if (activeAssignments)
            {
                throw Conflict(
                    "Resource role cannot be archived while active assessment assignments exist.");
            }
        }

        role.IsArchived =
            !restore;

        role.UpdatedByUserId =
            current.UserId;

        role.UpdatedAtUtc =
            DateTime.UtcNow;

        role.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            db,
            cancellationToken);

        return role;
    }

    public async Task<IReadOnlyList<AssessmentResourceAssignment>>
        ListAssessmentAssignmentsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            bool includeEnded = false,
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
            db.Set<AssessmentResourceAssignment>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId);

        if (!includeEnded)
        {
            query =
                query.Where(
                    x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.EffectiveFromUtc)
            .ThenBy(x => x.AssignedUserId)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<AssessmentResourceAssignment>
        AssignAssessmentResourceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            AssignAssessmentResourceRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            assessmentId,
            requireMutable: true,
            cancellationToken);

        var role =
            await RequireResourceRoleAsync(
                db,
                request.ResourceRoleDefinitionId,
                cancellationToken);

        if (role.IsArchived)
        {
            throw Conflict(
                "Archived resource roles cannot be assigned.");
        }

        ValidateDateRange(
            request.EffectiveFromUtc,
            request.EffectiveToUtc);

                var scheduleConflicts =
            await _assessmentScheduling
                .FindAssignmentConflictsAsync(
                    db,
                    organizationId,
                    assessmentId,
                    request.AssignedUserId,
                    request.EffectiveFromUtc
                        .ToUniversalTime(),
                    request.EffectiveToUtc?
                        .ToUniversalTime(),
                    cancellationToken);

        if (
            request.AllowScheduleConflictOverride &&
            string.IsNullOrWhiteSpace(
                request.ScheduleConflictOverrideReason))
        {
            throw Validation(
                "A resource scheduling conflict override requires a reason.");
        }

        if (
            scheduleConflicts.Count > 0 &&
            !request.AllowScheduleConflictOverride)
        {
            throw Conflict(
                "The requested resource is already assigned to another Assessment with an overlapping schedule.");
        }

        if (
            scheduleConflicts.Count > 0 &&
            request.AllowScheduleConflictOverride &&
            !current.HasPermission(
                ArtyPermissions.Calendar.Manage))
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status403Forbidden,
                "Overriding an Assessment resource scheduling conflict requires calendar.manage.");
        }
var duplicate =
            await db
                .Set<AssessmentResourceAssignment>()
                .AnyAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.ResourceRoleDefinitionId ==
                            role.Id &&
                        x.AssignedUserId ==
                            request.AssignedUserId &&
                        x.IsActive,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "The user already has an active assignment for this assessment resource role.");
        }

        var assignment =
            new AssessmentResourceAssignment
            {
                AssessmentId =
                    assessmentId,

                ResourceRoleDefinitionId =
                    role.Id,

                AssignedUserId =
                    request.AssignedUserId,

                EffectiveFromUtc =
                    request.EffectiveFromUtc
                        .ToUniversalTime(),

                EffectiveToUtc =
                    request.EffectiveToUtc?
                        .ToUniversalTime(),

                IsActive =
                    true,
                IsPrimary =
                    request.IsPrimary,

                AssignmentReason =
                    OptionalText(
                        request.AssignmentReason,
                        4000),

                AssignedByUserId =
                    current.UserId,

                AssignedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentResourceAssignment>()
            .Add(assignment);

                AssessmentSchedulingTenantService.AddAudit(
            db,
            assignment.Id,
            "AssessmentResourceAssignment",
            assessmentId,
            calendarItemId: null,
            current,
            organizationId,
            scheduleConflicts.Count > 0 &&
            request.AllowScheduleConflictOverride
                ? "ResourceAssignedWithConflictOverride"
                : "ResourceAssigned",
            new
            {
                assignment.ResourceRoleDefinitionId,
                assignment.AssignedUserId,
                assignment.IsPrimary,
                assignment.EffectiveFromUtc,
                assignment.EffectiveToUtc,

                ConflictOverride =
                    scheduleConflicts.Count > 0 &&
                    request.AllowScheduleConflictOverride,

                OverrideReason =
                    request.ScheduleConflictOverrideReason,

                ScheduleConflicts =
                    scheduleConflicts
            });
await SaveAsync(
            db,
            cancellationToken);

        return assignment;
    }

        public async Task<AssessmentResourceAssignment>
        SetAssessmentResourcePrimaryAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assignmentId,
            SetAssessmentResourcePrimaryRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var assignment =
            await db
                .Set<AssessmentResourceAssignment>()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                        assignmentId,
                    cancellationToken) ??
            throw NotFound(
                "Assessment resource assignment was not found.");

        await RequireAssessmentAsync(
            db,
            assignment.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            assignment.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (!assignment.IsActive)
        {
            throw Conflict(
                "Ended assessment resource assignments cannot change Primary designation.");
        }

        assignment.IsPrimary =
            request.IsPrimary;

        assignment.ConcurrencyToken =
            Guid.NewGuid();

        AssessmentSchedulingTenantService.AddAudit(
            db,
            assignment.Id,
            "AssessmentResourceAssignment",
            assignment.AssessmentId,
            calendarItemId: null,
            current,
            organizationId,
            "ResourcePrimaryDesignationChanged",
            new
            {
                assignment.ResourceRoleDefinitionId,
                assignment.AssignedUserId,
                assignment.IsPrimary
            });

        await SaveAsync(
            db,
            cancellationToken);

        return assignment;
    }

public async Task EndAssessmentResourceAssignmentAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid assignmentId,
        EndAssessmentResourceAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var assignment =
            await db
                .Set<AssessmentResourceAssignment>()
                .SingleOrDefaultAsync(
                    x => x.Id == assignmentId,
                    cancellationToken) ??
            throw NotFound(
                "Assessment resource assignment was not found.");

        await RequireAssessmentAsync(
            db,
            assignment.AssessmentId,
            requireMutable: true,
            cancellationToken);

        RequireConcurrency(
            assignment.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (!assignment.IsActive)
        {
            throw Conflict(
                "Assessment resource assignment is already ended.");
        }

        var now =
            DateTime.UtcNow;

        assignment.IsActive =
            false;

        assignment.EffectiveToUtc =
            assignment.EffectiveToUtc.HasValue &&
            assignment.EffectiveToUtc.Value < now
                ? assignment.EffectiveToUtc
                : now;

        assignment.EndedByUserId =
            current.UserId;

        assignment.EndedAtUtc =
            now;

        assignment.ConcurrencyToken =
            Guid.NewGuid();

                AssessmentSchedulingTenantService.AddAudit(
            db,
            assignment.Id,
            "AssessmentResourceAssignment",
            assignment.AssessmentId,
            calendarItemId: null,
            current,
            organizationId,
            "ResourceAssignmentEnded",
            new
            {
                assignment.ResourceRoleDefinitionId,
                assignment.AssignedUserId,
                assignment.EffectiveToUtc,
                Reason =
                    request.Reason
            });
await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task<IReadOnlyList<AssessmentWorkItem>>
        ListWorkItemsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid? assessmentId = null,
            bool includeArchived = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        if (assessmentId.HasValue)
        {
            await RequireAssessmentAsync(
                db,
                assessmentId.Value,
                requireMutable: false,
                cancellationToken);
        }

        var query =
            db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .AsQueryable();

        if (assessmentId.HasValue)
        {
            query =
                query.Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId.Value);
        }

        if (!includeArchived)
        {
            query =
                query.Where(
                    x => !x.IsArchived);
        }

        return await query
            .OrderBy(x => x.DueAtUtc)
            .ThenBy(x => x.Title)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<AssessmentWorkItem?>
        GetWorkItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        return await db
            .Set<AssessmentWorkItem>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == workItemId,
                cancellationToken);
    }

    public async Task<WorkItemResult>
        CreateWorkItemAsync(
            TenantDbContext db,
            Guid organizationId,
            CreateWorkItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        if (request.AssessmentId.HasValue)
        {
            await RequireAssessmentAsync(
                db,
                request.AssessmentId.Value,
                requireMutable: true,
                cancellationToken);
        }

        await ValidateOwnerRoleAsync(
            db,
            request.OwnerResourceRoleDefinitionId,
            cancellationToken);

        ValidateOptionalDateRange(
            request.StartAtUtc,
            request.DueAtUtc);

        var workItemKey =
            OptionalText(
                request.WorkItemKey,
                200);

        if (workItemKey is null)
        {
            workItemKey =
                await TargetFriendlyNumberAllocator
                    .AllocateAsync(
                        db,
                        TargetFriendlyNumberPrefixes.Task,
                        cancellationToken);
        }

        var duplicate =
            await db
                .Set<AssessmentWorkItem>()
                .AnyAsync(
                    x =>
                        x.WorkItemKey ==
                            workItemKey,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "Work item key already exists for this target.");
        }

        var item =
            new AssessmentWorkItem
            {
                AssessmentId =
                    request.AssessmentId,

                WorkItemKey =
                    workItemKey,

                Title =
                    RequireText(
                        request.Title,
                        nameof(request.Title),
                        500),

                Description =
                    OptionalText(
                        request.Description,
                        8000),

                Status =
                    WorkItemStatuses.Backlog,

                Priority =
                    NormalizePriority(
                        request.Priority),

                OwnerUserId =
                    request.OwnerUserId,

                OwnerResourceRoleDefinitionId =
                    request.OwnerResourceRoleDefinitionId,

                StartAtUtc =
                    request.StartAtUtc?
                        .ToUniversalTime(),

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

        db.Set<AssessmentWorkItem>()
            .Add(item);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "Created",
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<WorkItemResult>
        UpdateWorkItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            UpdateWorkItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireWorkItemAsync(
                db,
                workItemId,
                cancellationToken);

        await RequireMutableAssessmentScopeAsync(
            db,
            item.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireMutable(item);

        await ValidateOwnerRoleAsync(
            db,
            request.OwnerResourceRoleDefinitionId,
            cancellationToken);

        ValidateOptionalDateRange(
            request.StartAtUtc,
            request.DueAtUtc);

        item.Title =
            RequireText(
                request.Title,
                nameof(request.Title),
                500);

        item.Description =
            OptionalText(
                request.Description,
                8000);

        item.Priority =
            NormalizePriority(
                request.Priority);

        item.OwnerUserId =
            request.OwnerUserId;

        item.OwnerResourceRoleDefinitionId =
            request.OwnerResourceRoleDefinitionId;

        item.StartAtUtc =
            request.StartAtUtc?
                .ToUniversalTime();

        item.DueAtUtc =
            request.DueAtUtc?
                .ToUniversalTime();

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "Updated",
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<WorkItemResult>
        TransitionWorkItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            TransitionWorkItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireWorkItemAsync(
                db,
                workItemId,
                cancellationToken);

        await RequireMutableAssessmentScopeAsync(
            db,
            item.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        RequireMutable(item);

        var toState =
            RequireText(
                request.ToState,
                nameof(request.ToState),
                50);

        if (!WorkItemStatuses.All.Contains(
                toState))
        {
            throw Validation(
                $"Unsupported work item state '{toState}'.");
        }

        var fromState =
            item.Status;

        if (!WorkItemLifecycleRules.CanTransition(
                fromState,
                toState))
        {
            throw Conflict(
                $"Work item cannot transition from '{fromState}' to '{toState}'.");
        }

        item.Status =
            toState;

        if (toState ==
            WorkItemStatuses.Complete)
        {
            item.CompletedAtUtc =
                DateTime.UtcNow;

            item.CompletedByUserId =
                current.UserId;
        }
        else
        {
            item.CompletedAtUtc =
                null;

            item.CompletedByUserId =
                null;
        }

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "LifecycleTransition",
            new
            {
                FromState =
                    fromState,

                ToState =
                    toState,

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

    public async Task<WorkItemResult>
        ArchiveWorkItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            ArchiveWorkItemRequest request,
            bool restore,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireWorkItemAsync(
                db,
                workItemId,
                cancellationToken);

        await RequireMutableAssessmentScopeAsync(
            db,
            item.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        if (restore && !item.IsArchived)
        {
            throw Conflict(
                "Work item is not archived.");
        }

        if (!restore && item.IsArchived)
        {
            throw Conflict(
                "Work item is already archived.");
        }

        item.IsArchived =
            !restore;

        item.ArchivedAtUtc =
            restore
                ? null
                : DateTime.UtcNow;

        item.ArchivedByUserId =
            restore
                ? null
                : current.UserId;

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            restore
                ? "Restored"
                : "Archived",
            null);

        await SaveAsync(
            db,
            cancellationToken);

        return ToResult(item);
    }

    public async Task<IReadOnlyList<AssessmentWorkItemAssignment>>
        ListWorkItemAssignmentsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            bool includeEnded = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireWorkItemAsync(
            db,
            workItemId,
            cancellationToken);

        var query =
            db.Set<AssessmentWorkItemAssignment>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.WorkItemId ==
                        workItemId);

        if (!includeEnded)
        {
            query =
                query.Where(
                    x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.AssignedAtUtc)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<AssessmentWorkItemAssignment>
        AssignWorkItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            AssignWorkItemRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireWorkItemAsync(
                db,
                workItemId,
                cancellationToken);

        await RequireMutableAssessmentScopeAsync(
            db,
            item.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedWorkItemConcurrencyToken);

        RequireMutable(item);

        ValidateDateRange(
            request.EffectiveFromUtc,
            request.EffectiveToUtc);

        var assignmentKind =
            RequireText(
                request.AssignmentKind,
                nameof(request.AssignmentKind),
                50);

        if (assignmentKind is not (
                WorkAssignmentKinds.Owner or
                WorkAssignmentKinds.Contributor or
                WorkAssignmentKinds.Reviewer or
                WorkAssignmentKinds.Approver or
                WorkAssignmentKinds.Observer))
        {
            throw Validation(
                $"Unsupported work assignment kind '{assignmentKind}'.");
        }

        var duplicate =
            await db
                .Set<AssessmentWorkItemAssignment>()
                .AnyAsync(
                    x =>
                        x.WorkItemId ==
                            item.Id &&
                        x.AssignedUserId ==
                            request.AssignedUserId &&
                        x.AssignmentKind ==
                            assignmentKind &&
                        x.IsActive,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "Equivalent active work assignment already exists.");
        }

        var assignment =
            new AssessmentWorkItemAssignment
            {
                WorkItemId =
                    item.Id,

                AssignedUserId =
                    request.AssignedUserId,

                AssignmentKind =
                    assignmentKind,

                EffectiveFromUtc =
                    request.EffectiveFromUtc
                        .ToUniversalTime(),

                EffectiveToUtc =
                    request.EffectiveToUtc?
                        .ToUniversalTime(),

                IsActive =
                    true,

                AssignedByUserId =
                    current.UserId,

                AssignedAtUtc =
                    DateTime.UtcNow,

                ChangeReason =
                    OptionalText(
                        request.ChangeReason,
                        4000),

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentWorkItemAssignment>()
            .Add(assignment);

        if (assignmentKind ==
            WorkAssignmentKinds.Owner)
        {
            item.OwnerUserId =
                request.AssignedUserId;
        }

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "AssignmentCreated",
            assignment);

        await SaveAsync(
            db,
            cancellationToken);

        return assignment;
    }

    public async Task EndWorkItemAssignmentAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid assignmentId,
        EndWorkItemAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var assignment =
            await db
                .Set<AssessmentWorkItemAssignment>()
                .SingleOrDefaultAsync(
                    x => x.Id == assignmentId,
                    cancellationToken) ??
            throw NotFound(
                "Work item assignment was not found.");

        var item =
            await RequireWorkItemAsync(
                db,
                assignment.WorkItemId,
                cancellationToken);

        await RequireMutableAssessmentScopeAsync(
            db,
            item.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedWorkItemConcurrencyToken);

        RequireConcurrency(
            assignment.ConcurrencyToken,
            request.ExpectedAssignmentConcurrencyToken);

        RequireMutable(item);

        if (!assignment.IsActive)
        {
            throw Conflict(
                "Work item assignment is already ended.");
        }

        var now =
            DateTime.UtcNow;

        assignment.IsActive =
            false;

        assignment.EffectiveToUtc =
            assignment.EffectiveToUtc.HasValue &&
            assignment.EffectiveToUtc.Value < now
                ? assignment.EffectiveToUtc
                : now;

        assignment.EndedByUserId =
            current.UserId;

        assignment.EndedAtUtc =
            now;

        assignment.ChangeReason =
            OptionalText(
                request.Reason,
                4000) ??
            assignment.ChangeReason;

        assignment.ConcurrencyToken =
            Guid.NewGuid();

        if (assignment.AssignmentKind ==
                WorkAssignmentKinds.Owner &&
            item.OwnerUserId ==
                assignment.AssignedUserId)
        {
            item.OwnerUserId =
                null;
        }

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "AssignmentEnded",
            new
            {
                assignment.Id,
                assignment.AssignedUserId,
                assignment.AssignmentKind,
                Reason =
                    request.Reason
            });

        await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task<IReadOnlyList<AssessmentWorkItemLink>>
        ListLinksAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            bool includeRevoked = false,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireWorkItemAsync(
            db,
            workItemId,
            cancellationToken);

        var query =
            db.Set<AssessmentWorkItemLink>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.WorkItemId ==
                        workItemId);

        if (!includeRevoked)
        {
            query =
                query.Where(
                    x => !x.IsRevoked);
        }

        return await query
            .OrderBy(x => x.CreatedAtUtc)
            .ToListAsync(
                cancellationToken);
    }

    public async Task<AssessmentWorkItemLink>
        AddLinkAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            CreateWorkItemLinkRequest request,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var item =
            await RequireWorkItemAsync(
                db,
                workItemId,
                cancellationToken);

        await RequireMutableAssessmentScopeAsync(
            db,
            item.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedWorkItemConcurrencyToken);

        RequireMutable(item);

        var linkType =
            RequireText(
                request.LinkType,
                nameof(request.LinkType),
                100);

        if (!WorkItemLinkTypes.All.Contains(
                linkType))
        {
            throw Validation(
                $"Unsupported work-item link type '{linkType}'.");
        }

        await ValidateLinkTargetAsync(
            db,
            item,
            linkType,
            request.TargetId,
            request.TargetVersionId,
            cancellationToken);

        var duplicate =
            await db
                .Set<AssessmentWorkItemLink>()
                .AnyAsync(
                    x =>
                        x.WorkItemId ==
                            item.Id &&
                        x.LinkType ==
                            linkType &&
                        x.TargetId ==
                            request.TargetId &&
                        x.TargetVersionId ==
                            request.TargetVersionId &&
                        !x.IsRevoked,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "Equivalent active work-item link already exists.");
        }

        var link =
            new AssessmentWorkItemLink
            {
                WorkItemId =
                    item.Id,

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

                CreatedAtUtc =
                    DateTime.UtcNow,

                CreatedByUserId =
                    current.UserId
            };

        db.Set<AssessmentWorkItemLink>()
            .Add(link);

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "LinkCreated",
            link);

        await SaveAsync(
            db,
            cancellationToken);

        return link;
    }

    public async Task RevokeLinkAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid linkId,
        RevokeWorkItemLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var link =
            await db
                .Set<AssessmentWorkItemLink>()
                .SingleOrDefaultAsync(
                    x => x.Id == linkId,
                    cancellationToken) ??
            throw NotFound(
                "Work-item link was not found.");

        var item =
            await RequireWorkItemAsync(
                db,
                link.WorkItemId,
                cancellationToken);

        await RequireMutableAssessmentScopeAsync(
            db,
            item.AssessmentId,
            cancellationToken);

        RequireConcurrency(
            item.ConcurrencyToken,
            request.ExpectedWorkItemConcurrencyToken);

        RequireMutable(item);

        if (link.IsRevoked)
        {
            throw Conflict(
                "Work-item link is already revoked.");
        }

        link.IsRevoked =
            true;

        link.RevokedAtUtc =
            DateTime.UtcNow;

        link.RevokedByUserId =
            current.UserId;

        Touch(
            item,
            current.UserId);

        AddHistory(
            db,
            item,
            current,
            organizationId,
            "LinkRevoked",
            link);

        await SaveAsync(
            db,
            cancellationToken);
    }

    public async Task<IReadOnlyList<AssessmentWorkItemHistory>>
        GetHistoryAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        await RequireWorkItemAsync(
            db,
            workItemId,
            cancellationToken);

        return await db
            .Set<AssessmentWorkItemHistory>()
            .AsNoTracking()
            .Where(
                x =>
                    x.WorkItemId ==
                    workItemId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(
                cancellationToken);
    }

    private static async Task ValidateLinkTargetAsync(
        TenantDbContext db,
        AssessmentWorkItem item,
        string linkType,
        Guid targetId,
        Guid? targetVersionId,
        CancellationToken cancellationToken)
    {
        if (linkType ==
            WorkItemLinkTypes.Assessment)
        {
            if (!item.AssessmentId.HasValue ||
                item.AssessmentId.Value !=
                    targetId)
            {
                throw Validation(
                    "Assessment link must match the work item's assessment scope.");
            }

            await RequireAssessmentAsync(
                db,
                targetId,
                requireMutable: false,
                cancellationToken);

            return;
        }

        if (linkType ==
            WorkItemLinkTypes.AssessmentNode)
        {
            if (!item.AssessmentId.HasValue)
            {
                throw Validation(
                    "Assessment-node links require an assessment-scoped work item.");
            }

            var exists =
                await db
                    .Set<AssessmentFrameworkNode>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                targetId &&
                            x.AssessmentId ==
                                item.AssessmentId.Value,
                        cancellationToken);

            if (!exists)
            {
                throw NotFound(
                    "Assessment-node target was not found in the work item's assessment.");
            }

            return;
        }

        if (linkType ==
            WorkItemLinkTypes.Finding)
        {
            if (!item.AssessmentId.HasValue)
            {
                throw Validation(
                    "Finding links require an assessment-scoped work item.");
            }

            var exists =
                await db
                    .Set<AssessmentFinding>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                targetId &&
                            x.AssessmentId ==
                                item.AssessmentId.Value,
                        cancellationToken);

            if (!exists)
            {
                throw NotFound(
                    "Finding target was not found in the work item's assessment.");
            }

            return;
        }

        if (linkType ==
            WorkItemLinkTypes.PoamPlan)
        {
            if (!item.AssessmentId.HasValue)
            {
                throw Validation(
                    "POA&M links require an assessment-scoped work item.");
            }

            var exists =
                await db
                    .Set<AssessmentPoamPlan>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                targetId &&
                            x.AssessmentId ==
                                item.AssessmentId.Value,
                        cancellationToken);

            if (!exists)
            {
                throw NotFound(
                    "POA&M plan target was not found in the work item's assessment.");
            }

            return;
        }

        if (linkType ==
            WorkItemLinkTypes.PoamItem)
        {
            if (!item.AssessmentId.HasValue)
            {
                throw Validation(
                    "POA&M item links require an assessment-scoped work item.");
            }

            var poamItem =
                await db
                    .Set<AssessmentPoamItem>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                            targetId,
                        cancellationToken);

            if (poamItem is null)
            {
                throw NotFound(
                    "POA&M item target was not found.");
            }

            var planMatches =
                await db
                    .Set<AssessmentPoamPlan>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                poamItem.PlanId &&
                            x.AssessmentId ==
                                item.AssessmentId.Value,
                        cancellationToken);

            if (!planMatches)
            {
                throw NotFound(
                    "POA&M item target was not found in the work item's assessment.");
            }

            return;
        }

        if (linkType ==
            WorkItemLinkTypes.CalendarItem)
        {
            var calendarItem =
                await db
                    .Set<ComplianceCalendarItem>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                            targetId,
                        cancellationToken);

            if (calendarItem is null)
            {
                throw NotFound(
                    "Calendar target was not found.");
            }

            if (item.AssessmentId.HasValue &&
                calendarItem.AssessmentId.HasValue &&
                item.AssessmentId.Value !=
                    calendarItem.AssessmentId.Value)
            {
                throw NotFound(
                    "Calendar target belongs to another assessment.");
            }

            return;
        }

        /*
         * Artifact, document, and technology records are
         * separate governed registries. Exact source IDs
         * are accepted only when supplied from those
         * trusted registry selectors.
         *
         * Versioned links must always pin an immutable
         * version identifier.
         */
        if (linkType is
            WorkItemLinkTypes.ArtifactVersion or
            WorkItemLinkTypes.ManagedDocumentVersion)
        {
            if (!targetVersionId.HasValue)
            {
                throw Validation(
                    "Versioned work-item links require TargetVersionId.");
            }

            return;
        }

        if (linkType is
            WorkItemLinkTypes.Artifact or
            WorkItemLinkTypes.ManagedDocument or
            WorkItemLinkTypes.Technology)
        {
            return;
        }

        throw Validation(
            $"Unsupported work-item link type '{linkType}'.");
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
            throw new WorkManagementTenantException(
                StatusCodes.Status401Unauthorized,
                "An active security context is required.");
        }

        if (current.TargetOrganizationId !=
            organizationId)
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status403Forbidden,
                "The requested organization does not match the active target organization.");
        }

        return current;
    }

    private static async Task RequireAssessmentAsync(
        TenantDbContext db,
        Guid assessmentId,
        bool requireMutable,
        CancellationToken cancellationToken)
    {
        var assessment =
            await db
                .Set<Assessment>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                        assessmentId,
                    cancellationToken) ??
            throw NotFound(
                "Assessment was not found.");

        if (requireMutable &&
            assessment.IsFinalized)
        {
            throw Conflict(
                "Finalized assessments are immutable.");
        }
    }

    private static async Task RequireMutableAssessmentScopeAsync(
        TenantDbContext db,
        Guid? assessmentId,
        CancellationToken cancellationToken)
    {
        if (!assessmentId.HasValue)
        {
            return;
        }

        await RequireAssessmentAsync(
            db,
            assessmentId.Value,
            requireMutable: true,
            cancellationToken);
    }

    private static async Task<ResourceRoleDefinition>
        RequireResourceRoleAsync(
            TenantDbContext db,
            Guid roleId,
            CancellationToken cancellationToken) =>
        await db
            .Set<ResourceRoleDefinition>()
            .SingleOrDefaultAsync(
                x => x.Id == roleId,
                cancellationToken) ??
        throw NotFound(
            "Resource role was not found.");

    private static async Task ValidateOwnerRoleAsync(
        TenantDbContext db,
        Guid? roleId,
        CancellationToken cancellationToken)
    {
        if (!roleId.HasValue)
        {
            return;
        }

        var role =
            await RequireResourceRoleAsync(
                db,
                roleId.Value,
                cancellationToken);

        if (role.IsArchived)
        {
            throw Conflict(
                "Archived resource roles cannot own work items.");
        }
    }

    private static async Task<AssessmentWorkItem>
        RequireWorkItemAsync(
            TenantDbContext db,
            Guid workItemId,
            CancellationToken cancellationToken) =>
        await db
            .Set<AssessmentWorkItem>()
            .SingleOrDefaultAsync(
                x => x.Id == workItemId,
                cancellationToken) ??
        throw NotFound(
            "Work item was not found.");

    private static void RequireMutable(
        AssessmentWorkItem item)
    {
        if (item.IsArchived)
        {
            throw Conflict(
                "Archived work items are immutable.");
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
                "The work-management record changed since it was loaded.");
        }
    }

    private static void ValidateDateRange(
        DateTime fromUtc,
        DateTime? toUtc)
    {
        if (toUtc.HasValue &&
            toUtc.Value.ToUniversalTime() <
                fromUtc.ToUniversalTime())
        {
            throw Validation(
                "EffectiveToUtc cannot precede EffectiveFromUtc.");
        }
    }

    private static void ValidateOptionalDateRange(
        DateTime? startUtc,
        DateTime? dueUtc)
    {
        if (startUtc.HasValue &&
            dueUtc.HasValue &&
            dueUtc.Value.ToUniversalTime() <
                startUtc.Value.ToUniversalTime())
        {
            throw Validation(
                "DueAtUtc cannot precede StartAtUtc.");
        }
    }

    private static string NormalizePriority(
        string value)
    {
        var normalized =
            RequireText(
                value,
                nameof(value),
                50);

        if (!WorkItemPriorities.All.Contains(
                normalized))
        {
            throw Validation(
                $"Unsupported work-item priority '{normalized}'.");
        }

        return normalized;
    }

    private static void Touch(
        AssessmentWorkItem item,
        Guid userId)
    {
        item.UpdatedByUserId =
            userId;

        item.UpdatedAtUtc =
            DateTime.UtcNow;

        item.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static void AddHistory(
        TenantDbContext db,
        AssessmentWorkItem item,
        ActiveSecurityContext current,
        Guid targetOrganizationId,
        string action,
        object? detail)
    {
        db.Set<AssessmentWorkItemHistory>()
            .Add(
                new AssessmentWorkItemHistory
                {
                    WorkItemId =
                        item.Id,

                    Action =
                        action,

                    SnapshotJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                item.Id,
                                item.AssessmentId,
                                item.WorkItemKey,
                                item.Title,
                                item.Status,
                                item.Priority,
                                item.OwnerUserId,
                                item.OwnerResourceRoleDefinitionId,
                                item.StartAtUtc,
                                item.DueAtUtc,
                                item.CompletedAtUtc,
                                item.IsArchived,
                                item.ConcurrencyToken
                            }),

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

    private static WorkItemResult ToResult(
        AssessmentWorkItem item) =>
        new(
            item.Id,
            item.AssessmentId,
            item.WorkItemKey,
            item.Title,
            item.Status,
            item.Priority,
            item.OwnerUserId,
            item.OwnerResourceRoleDefinitionId,
            item.StartAtUtc,
            item.DueAtUtc,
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
            throw new WorkManagementTenantException(
                StatusCodes.Status409Conflict,
                "The work-management record changed concurrently.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status409Conflict,
                "The work-management operation violated a persistence constraint.",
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

    private static WorkManagementTenantException NotFound(
        string message) =>
        new(
            StatusCodes.Status404NotFound,
            message);

    private static WorkManagementTenantException Conflict(
        string message) =>
        new(
            StatusCodes.Status409Conflict,
            message);

    private static WorkManagementTenantException Validation(
        string message) =>
        new(
            StatusCodes.Status400BadRequest,
            message);
}

public sealed class WorkManagementTenantException
    : Exception
{
    public WorkManagementTenantException(
        int statusCode,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;
    }

    public WorkManagementTenantException(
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
