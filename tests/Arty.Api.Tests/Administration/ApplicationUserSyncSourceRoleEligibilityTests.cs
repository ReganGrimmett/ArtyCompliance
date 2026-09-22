using System.Reflection;
using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Administration;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Administration;

public sealed class ApplicationUserSyncSourceRoleEligibilityTests
{
    private static readonly Guid StandardUserRoleId =
        Guid.Parse(
            "55555555-5555-5555-5555-555555555555");

    [Fact]
    public async Task Unused_standard_user_role_is_valid_when_inside_actor_ceiling()
    {
        await using var db =
            CreateDb();

        var targetId =
            Guid.NewGuid();

        var role =
            new ArtyRole
            {
                Id = StandardUserRoleId,
                Name = "User",
                Scope = "Organization"
            };

        var viewPermission =
            new Permission
            {
                Name = ArtyPermissions.Users.View,
                Module = "Administration"
            };

        var managePermission =
            new Permission
            {
                Name = ArtyPermissions.Users.Manage,
                Module = "Administration"
            };

        db.AddRange(
            role,
            viewPermission,
            managePermission,
            new RolePermission
            {
                Role = role,
                RoleId = role.Id,
                Permission = viewPermission,
                PermissionId = viewPermission.Id
            },
            new RolePermission
            {
                Role = role,
                RoleId = role.Id,
                Permission = managePermission,
                PermissionId = managePermission.Id
            });

        await db.SaveChangesAsync();

        Assert.False(
            await db.OrganizationMemberships
                .AnyAsync(
                    member =>
                        member.RoleId == role.Id));

        var current =
            Context(
                targetId,
                ArtyPermissions.Users.View,
                ArtyPermissions.Users.Manage);

        var service =
            new ApplicationUserSyncSourceService(
                db,
                null!,
                null!,
                null!);

        var result =
            await InvokeRoleAsync(
                service,
                new ApplicationUserDirectoryTarget(
                    "Organization",
                    targetId),
                current,
                role.Id);

        Assert.NotNull(
            result);

        var name =
            result
                .GetType()
                .GetProperty(
                    "Name",
                    BindingFlags.Instance |
                    BindingFlags.Public)?
                .GetValue(
                    result) as string;

        Assert.Equal(
            "User",
            name);
    }

    [Fact]
    public async Task Arbitrary_unbound_organization_role_remains_ineligible()
    {
        await using var db =
            CreateDb();

        var targetId =
            Guid.NewGuid();

        var role =
            new ArtyRole
            {
                Name = "Unbound organization role",
                Scope = "Organization"
            };

        var permission =
            new Permission
            {
                Name = ArtyPermissions.Users.View,
                Module = "Administration"
            };

        db.AddRange(
            role,
            permission,
            new RolePermission
            {
                Role = role,
                RoleId = role.Id,
                Permission = permission,
                PermissionId = permission.Id
            });

        await db.SaveChangesAsync();

        var current =
            Context(
                targetId,
                ArtyPermissions.Users.View);

        var service =
            new ApplicationUserSyncSourceService(
                db,
                null!,
                null!,
                null!);

        var exception =
            await Assert.ThrowsAsync<
                ApplicationUserDirectoryException>(
                    async () =>
                        await InvokeRoleAsync(
                            service,
                            new ApplicationUserDirectoryTarget(
                                "Organization",
                                targetId),
                            current,
                            role.Id));

        Assert.Equal(
            403,
            exception.StatusCode);

        Assert.Equal(
            "users.sync-source.role_denied",
            exception.Code);
    }

    private static ActiveSecurityContext Context(
        Guid targetId,
        params string[] permissions)
    {
        return new ActiveSecurityContext(
            Guid.NewGuid(),
            targetId,
            targetId,
            null,
            AccessPath.DirectMember,
            null,
            null,
            new HashSet<string>(
                permissions,
                StringComparer.Ordinal));
    }

    private static ArtyDbContext CreateDb()
    {
        return new ArtyDbContext(
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(
                    "application-user-sync-role-" +
                    Guid.NewGuid().ToString("N"))
                .Options);
    }

    private static async Task<object> InvokeRoleAsync(
        ApplicationUserSyncSourceService service,
        ApplicationUserDirectoryTarget target,
        ActiveSecurityContext current,
        Guid roleId)
    {
        var method =
            typeof(ApplicationUserSyncSourceService)
                .GetMethod(
                    "RoleAsync",
                    BindingFlags.Instance |
                    BindingFlags.NonPublic)
            ?? throw new InvalidOperationException(
                "ApplicationUserSyncSourceService.RoleAsync was not found.");

        object? invocation;

        try
        {
            invocation =
                method.Invoke(
                    service,
                    new object?[]
                    {
                        target,
                        current,
                        roleId,
                        CancellationToken.None
                    });
        }
        catch (TargetInvocationException exception)
        {
            throw exception.InnerException
                ?? exception;
        }

        var task =
            invocation as Task
            ?? throw new InvalidOperationException(
                "RoleAsync did not return a Task.");

        await task;

        var resultProperty =
            task.GetType()
                .GetProperty(
                    "Result",
                    BindingFlags.Instance |
                    BindingFlags.Public);

        return resultProperty?.GetValue(
            task)
            ?? throw new InvalidOperationException(
                "RoleAsync returned no role snapshot.");
    }
}