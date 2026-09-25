using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.WorkManagement;

/*
 * STEP240OBR35BB2BA_TASK_MUTATION_AUTHORITY
 *
 * This is an authorization and directory boundary around the
 * existing canonical WorkManagementTenantService. It does not
 * introduce another Task aggregate or another persistence model.
 *
 * The canonical Work.Create / Work.Manage / Work.Assign permissions
 * remain separate.
 */
public sealed class WorkManagementTaskWorkspaceMutationService
{
    private const int MaximumSearchLength =
        200;

    private const int MaximumTake =
        100;

    private readonly ArtyDbContext
        _controlDb;

    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly WorkManagementTenantService
        _workManagement;

    public WorkManagementTaskWorkspaceMutationService(
        ArtyDbContext controlDb,
        ICurrentSecurityContext securityContext,
        WorkManagementTenantService workManagement)
    {
        _controlDb =
            controlDb ??
            throw new ArgumentNullException(
                nameof(controlDb));

        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));

        _workManagement =
            workManagement ??
            throw new ArgumentNullException(
                nameof(workManagement));
    }

    public async Task<
        WorkManagementTaskWorkspaceOptionsResult>
        ListOptionsAsync(
            TenantDbContext tenantDb,
            Guid organizationId,
            string kind,
            string intent,
            string? search,
            int take,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            tenantDb);

        var normalizedKind =
            NormalizeKind(
                kind);

        var normalizedIntent =
            NormalizeIntent(
                intent);

        var current =
            await RequireContextAsync(
                organizationId,
                PermissionForIntent(
                    normalizedIntent),
                cancellationToken);

        var normalizedSearch =
            NormalizeSearch(
                search);

        var normalizedTake =
            take <= 0
                ? 50
                : Math.Min(
                    take,
                    MaximumTake);

        IReadOnlyList<
            WorkManagementTaskWorkspaceOption>
            items =
                normalizedKind switch
                {
                    "User" =>
                        await ListUsersAsync(
                            current,
                            organizationId,
                            normalizedSearch,
                            normalizedTake,
                            cancellationToken),

                    "ResourceRole" =>
                        await ListResourceRolesAsync(
                            tenantDb,
                            normalizedSearch,
                            normalizedTake,
                            cancellationToken),

                    "Assessment" =>
                        await ListAssessmentsAsync(
                            tenantDb,
                            current,
                            normalizedSearch,
                            normalizedTake,
                            cancellationToken),

                    _ =>
                        throw Validation(
                            "Unsupported Task selector kind.")
                };

        ValidateKindIntent(
            normalizedKind,
            normalizedIntent);

        return new(
            normalizedKind,
            normalizedIntent,
            items);
    }

    public async Task<WorkItemResult>
        CreateAsync(
            TenantDbContext tenantDb,
            Guid organizationId,
            CreateWorkItemRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            tenantDb);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Work.Create,
                cancellationToken);

        RequireAssessmentScope(
            current,
            request.AssessmentId);

        if (request.OwnerUserId.HasValue)
        {
            await RequireAssignableUserAsync(
                current,
                organizationId,
                request.OwnerUserId.Value,
                cancellationToken);
        }

        return await _workManagement
            .CreateWorkItemAsync(
                tenantDb,
                organizationId,
                request,
                cancellationToken);
    }

    public async Task<WorkItemResult>
        UpdateAsync(
            TenantDbContext tenantDb,
            Guid organizationId,
            Guid workItemId,
            UpdateWorkItemRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            tenantDb);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Work.Manage,
                cancellationToken);

        _ =
            await RequireScopedItemAsync(
                tenantDb,
                current,
                workItemId,
                cancellationToken);

        if (request.OwnerUserId.HasValue)
        {
            await RequireAssignableUserAsync(
                current,
                organizationId,
                request.OwnerUserId.Value,
                cancellationToken);
        }

        return await _workManagement
            .UpdateWorkItemAsync(
                tenantDb,
                organizationId,
                workItemId,
                request,
                cancellationToken);
    }

    public async Task<WorkItemResult>
        TransitionAsync(
            TenantDbContext tenantDb,
            Guid organizationId,
            Guid workItemId,
            TransitionWorkItemRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            tenantDb);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Work.Manage,
                cancellationToken);

        _ =
            await RequireScopedItemAsync(
                tenantDb,
                current,
                workItemId,
                cancellationToken);

        return await _workManagement
            .TransitionWorkItemAsync(
                tenantDb,
                organizationId,
                workItemId,
                request,
                cancellationToken);
    }

    public async Task<WorkItemResult>
        ArchiveAsync(
            TenantDbContext tenantDb,
            Guid organizationId,
            Guid workItemId,
            ArchiveWorkItemRequest request,
            bool restore,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            tenantDb);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Work.Manage,
                cancellationToken);

        _ =
            await RequireScopedItemAsync(
                tenantDb,
                current,
                workItemId,
                cancellationToken);

        return await _workManagement
            .ArchiveWorkItemAsync(
                tenantDb,
                organizationId,
                workItemId,
                request,
                restore,
                cancellationToken);
    }

    public async Task<AssessmentWorkItemAssignment>
        AssignAsync(
            TenantDbContext tenantDb,
            Guid organizationId,
            Guid workItemId,
            AssignWorkItemRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            tenantDb);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Work.Assign,
                cancellationToken);

        _ =
            await RequireScopedItemAsync(
                tenantDb,
                current,
                workItemId,
                cancellationToken);

        await RequireAssignableUserAsync(
            current,
            organizationId,
            request.AssignedUserId,
            cancellationToken);

        return await _workManagement
            .AssignWorkItemAsync(
                tenantDb,
                organizationId,
                workItemId,
                request,
                cancellationToken);
    }

    public async Task EndAssignmentAsync(
        TenantDbContext tenantDb,
        Guid organizationId,
        Guid assignmentId,
        EndWorkItemAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            tenantDb);

        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireContextAsync(
                organizationId,
                ArtyPermissions.Work.Assign,
                cancellationToken);

        var assignment =
            await tenantDb
                .Set<AssessmentWorkItemAssignment>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            assignmentId,
                    cancellationToken)
            ??
            throw NotFound(
                "Task assignment was not found.");

        _ =
            await RequireScopedItemAsync(
                tenantDb,
                current,
                assignment.WorkItemId,
                cancellationToken);

        await _workManagement
            .EndWorkItemAssignmentAsync(
                tenantDb,
                organizationId,
                assignmentId,
                request,
                cancellationToken);
    }

    public async Task RequireAssignableUserAsync(
        ActiveSecurityContext current,
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw Validation(
                "A valid Arty user is required.");
        }

        var allowedOrganizations =
            AllowedPrincipalOrganizations(
                current,
                organizationId);

        var normalizedUserId =
            userId
                .ToString("D")
                .ToLowerInvariant();

        var exists =
            await (
                from membership
                    in _controlDb
                        .OrganizationMemberships
                        .AsNoTracking()

                join user
                    in _controlDb
                        .Users
                        .AsNoTracking()
                    on membership.UserId
                    equals user.Id

                join organization
                    in _controlDb
                        .Organizations
                        .AsNoTracking()
                    on membership.OrganizationId
                    equals organization.Id

                where
                    allowedOrganizations.Contains(
                        membership.OrganizationId) &&
                    organization.IsActive &&
                    user.IsActive &&
                    user.Id.ToLower() ==
                        normalizedUserId

                select user.Id
            )
            .AnyAsync(
                cancellationToken);

        if (!exists)
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status403Forbidden,
                "The selected Arty user is not assignable in the active target context.");
        }
    }

    private async Task<
        IReadOnlyList<
            WorkManagementTaskWorkspaceOption>>
        ListUsersAsync(
            ActiveSecurityContext current,
            Guid organizationId,
            string search,
            int take,
            CancellationToken cancellationToken)
    {
        var allowedOrganizations =
            AllowedPrincipalOrganizations(
                current,
                organizationId);

        var query =
            from membership
                in _controlDb
                    .OrganizationMemberships
                    .AsNoTracking()

            join user
                in _controlDb
                    .Users
                    .AsNoTracking()
                on membership.UserId
                equals user.Id

            join organization
                in _controlDb
                    .Organizations
                    .AsNoTracking()
                on membership.OrganizationId
                equals organization.Id

            where
                allowedOrganizations.Contains(
                    membership.OrganizationId) &&
                organization.IsActive &&
                user.IsActive

            select new
            {
                user.Id,
                user.DisplayName,
                user.Email,
                OrganizationId =
                    membership.OrganizationId
            };

        if (search.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        value.DisplayName
                            .ToLower()
                            .Contains(
                                search) ||
                        (
                            value.Email != null &&
                            value.Email
                                .ToLower()
                                .Contains(
                                    search)
                        ) ||
                        value.Id
                            .ToLower()
                            .Contains(
                                search));
        }

        var rows =
            await query
                .OrderBy(
                    value =>
                        value.DisplayName)
                .ThenBy(
                    value =>
                        value.Email)
                .ThenBy(
                    value =>
                        value.Id)
                .Take(
                    Math.Min(
                        MaximumTake * 4,
                        Math.Max(
                            take * 4,
                            take)))
                .ToArrayAsync(
                    cancellationToken);

        var result =
            new List<
                WorkManagementTaskWorkspaceOption>(
                    take);

        var seen =
            new HashSet<Guid>();

        foreach (var row in rows)
        {
            if (
                !Guid.TryParse(
                    row.Id,
                    out var id) ||
                !seen.Add(
                    id))
            {
                continue;
            }

            var label =
                string.IsNullOrWhiteSpace(
                    row.DisplayName)
                    ? row.Email ??
                        id.ToString("D")
                    : row.DisplayName.Trim();

            result.Add(
                new(
                    id,
                    "User",
                    label,
                    string.IsNullOrWhiteSpace(
                        row.Email)
                        ? null
                        : row.Email.Trim(),
                    row.OrganizationId));

            if (result.Count >= take)
            {
                break;
            }
        }

        return result;
    }

    private static async Task<
        IReadOnlyList<
            WorkManagementTaskWorkspaceOption>>
        ListResourceRolesAsync(
            TenantDbContext tenantDb,
            string search,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            tenantDb
                .Set<ResourceRoleDefinition>()
                .AsNoTracking()
                .Where(
                    value =>
                        !value.IsArchived);

        if (search.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        value.Name
                            .ToLower()
                            .Contains(
                                search) ||
                        value.RoleKey
                            .ToLower()
                            .Contains(
                                search));
        }

        return await query
            .OrderBy(
                value =>
                    value.Name)
            .ThenBy(
                value =>
                    value.RoleKey)
            .Take(
                take)
            .Select(
                value =>
                    new
                        WorkManagementTaskWorkspaceOption(
                            value.Id,
                            "ResourceRole",
                            value.Name,
                            value.RoleKey,
                            null))
            .ToArrayAsync(
                cancellationToken);
    }

    private static async Task<
        IReadOnlyList<
            WorkManagementTaskWorkspaceOption>>
        ListAssessmentsAsync(
            TenantDbContext tenantDb,
            ActiveSecurityContext current,
            string search,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            tenantDb
                .Set<Assessment>()
                .AsNoTracking()
                .Where(
                    value =>
                        !value.IsFinalized);

        if (current.AssessmentId.HasValue)
        {
            var assessmentId =
                current.AssessmentId.Value;

            query =
                query.Where(
                    value =>
                        value.Id ==
                            assessmentId);
        }

        if (search.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        value.Name
                            .ToLower()
                            .Contains(
                                search) ||
                        value.Status
                            .ToLower()
                            .Contains(
                                search));
        }

        return await query
            .OrderBy(
                value =>
                    value.Name)
            .ThenBy(
                value =>
                    value.Id)
            .Take(
                take)
            .Select(
                value =>
                    new
                        WorkManagementTaskWorkspaceOption(
                            value.Id,
                            "Assessment",
                            value.Name,
                            value.Status,
                            null))
            .ToArrayAsync(
                cancellationToken);
    }

    private static async Task<AssessmentWorkItem>
        RequireScopedItemAsync(
            TenantDbContext tenantDb,
            ActiveSecurityContext current,
            Guid workItemId,
            CancellationToken cancellationToken)
    {
        if (workItemId == Guid.Empty)
        {
            throw Validation(
                "A valid Task identifier is required.");
        }

        var item =
            await tenantDb
                .Set<AssessmentWorkItem>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            workItemId,
                    cancellationToken)
            ??
            throw NotFound(
                "Task was not found.");

        RequireAssessmentScope(
            current,
            item.AssessmentId);

        return item;
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            string permission,
            CancellationToken cancellationToken)
    {
        if (organizationId == Guid.Empty)
        {
            throw Validation(
                "A valid target Organization is required.");
        }

        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
            ??
            throw new WorkManagementTenantException(
                StatusCodes.Status401Unauthorized,
                "An active security context is required.");

        if (
            current.UserId ==
                Guid.Empty ||
            current.TargetOrganizationId !=
                organizationId)
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status403Forbidden,
                "The requested Organization does not match the active target Organization.");
        }

        if (
            !current.Permissions.Contains(
                permission))
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status403Forbidden,
                $"The active security context does not grant '{permission}'.");
        }

        return current;
    }

    private static void RequireAssessmentScope(
        ActiveSecurityContext current,
        Guid? assessmentId)
    {
        if (!current.AssessmentId.HasValue)
        {
            return;
        }

        if (
            !assessmentId.HasValue ||
            assessmentId.Value !=
                current.AssessmentId.Value)
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status403Forbidden,
                "The Task is outside the active Assessment security context.");
        }
    }

    private static Guid[]
        AllowedPrincipalOrganizations(
            ActiveSecurityContext current,
            Guid targetOrganizationId)
    {
        var result =
            new HashSet<Guid>
            {
                targetOrganizationId
            };

        if (
            current.AccessPath ==
                AccessPath.ProviderDelegated &&
            current.ActorOrganizationId.HasValue &&
            current.ActorOrganizationId.Value !=
                Guid.Empty &&
            current.ActorOrganizationId.Value !=
                targetOrganizationId)
        {
            result.Add(
                current.ActorOrganizationId.Value);
        }

        return result.ToArray();
    }

    private static string PermissionForIntent(
        string intent) =>
        intent switch
        {
            "Create" =>
                ArtyPermissions.Work.Create,

            "Manage" =>
                ArtyPermissions.Work.Manage,

            "Assign" =>
                ArtyPermissions.Work.Assign,

            _ =>
                throw Validation(
                    "Unsupported Task mutation intent.")
        };

    private static void ValidateKindIntent(
        string kind,
        string intent)
    {
        var valid =
            kind switch
            {
                "User" =>
                    intent is
                        "Create" or
                        "Manage" or
                        "Assign",

                "ResourceRole" =>
                    intent is
                        "Create" or
                        "Manage",

                "Assessment" =>
                    intent ==
                        "Create",

                _ =>
                    false
            };

        if (!valid)
        {
            throw Validation(
                $"Task selector kind '{kind}' is not available for intent '{intent}'.");
        }
    }

    private static string NormalizeKind(
        string kind)
    {
        if (
            string.Equals(
                kind,
                "user",
                StringComparison.OrdinalIgnoreCase))
        {
            return "User";
        }

        if (
            string.Equals(
                kind,
                "resource-role",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                kind,
                "resourcerole",
                StringComparison.OrdinalIgnoreCase))
        {
            return "ResourceRole";
        }

        if (
            string.Equals(
                kind,
                "assessment",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Assessment";
        }

        throw Validation(
            "Unsupported Task selector kind.");
    }

    private static string NormalizeIntent(
        string intent)
    {
        if (
            string.Equals(
                intent,
                "create",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Create";
        }

        if (
            string.Equals(
                intent,
                "manage",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Manage";
        }

        if (
            string.Equals(
                intent,
                "assign",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Assign";
        }

        throw Validation(
            "Unsupported Task mutation intent.");
    }

    private static string NormalizeSearch(
        string? search)
    {
        var normalized =
            search?
                .Trim()
                .ToLowerInvariant() ??
            string.Empty;

        if (
            normalized.Length >
                MaximumSearchLength)
        {
            throw Validation(
                $"Task selector search cannot exceed {MaximumSearchLength} characters.");
        }

        return normalized;
    }

    private static WorkManagementTenantException
        Validation(
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            message);

    private static WorkManagementTenantException
        NotFound(
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            message);
}