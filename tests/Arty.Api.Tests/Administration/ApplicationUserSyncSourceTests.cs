using System.Reflection;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Administration;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Api.Services.Security;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Arty.Api.Endpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Tests.Administration;

public sealed class ApplicationUserSyncSourceTests
{
    [Fact]
    public async Task Approval_is_durable_and_does_not_provision_or_grant_roles()
    {
        await using var f = await Fixture.Create();
        var result = await f.Approve();
        Assert.Equal("Approved", result.Source.ConfigurationStatus);
        Assert.False(result.Source.ProvisioningPerformedByThisOperation);
        Assert.False(result.WasReplay);
        Assert.Equal(1, result.Source.CurrentVersionNumber);
        Assert.Equal(f.Actor.Id, result.AppliedVersion.ApprovedByUserId.ToString());
        Assert.Equal(f.Role.Id, result.AppliedVersion.InitialRoleId);
        Assert.Single(await f.Db.ApplicationUserSyncSources.ToArrayAsync());
        Assert.Single(await f.Db.ApplicationUserSyncSourceVersions.ToArrayAsync());
        var audit = Assert.Single(await f.Db.SecurityAuditEvents.ToArrayAsync());
        Assert.Equal("users.sync-source.approved", audit.EventType);
        Assert.Equal(f.Target.Id, audit.TargetOrganizationId);
        Assert.Equal(f.Request.IdempotencyKey.ToString("D"), audit.CorrelationId);
        Assert.Equal(1, await f.Db.Users.CountAsync());
        Assert.Equal(1, await f.Db.OrganizationMemberships.CountAsync());
        Assert.Equal(2, await f.Db.RolePermissions.CountAsync());
        Assert.Empty(await f.Db.UserExternalIdentities.ToArrayAsync());
    }

    [Fact]
    public async Task Reads_are_bounded_target_scoped_and_do_not_call_Microsoft()
    {
        await using var f = await Fixture.Create();
        await f.Approve();
        f.Preview.Fail = true;
        f.Connections.Fail = true;
        var list = await f.Service.ListAsync(f.Target, 1, 1);
        Assert.Equal(1, list.TotalCount);
        Assert.Single(list.Items);
        Assert.Equal(1, f.Preview.Calls);
        Assert.Empty((await f.Service.ListAsync(f.Target, 2, 1)).Items);
        Assert.Equal(1, (await f.Service.GetAsync(f.Target, f.SourceId)).CurrentVersionNumber);
    }

    [Theory]
    [InlineData("operation")]
    [InlineData("token")]
    [InlineData("provider")]
    [InlineData("application")]
    [InlineData("connection")]
    [InlineData("version")]
    [InlineData("role")]
    [InlineData("source")]
    [InlineData("empty-reason")]
    [InlineData("control-reason")]
    [InlineData("long-reason")]
    public async Task Invalid_input_fails_before_external_calls(string field)
    {
        await using var f = await Fixture.Create();
        var request = field switch {
            "operation" => f.Request with { IdempotencyKey = Guid.Empty },
            "token" => f.Request with { ExpectedConcurrencyToken = Guid.Empty },
            "provider" => f.Request with { IdentityProviderId = Guid.Empty },
            "application" => f.Request with { EnterpriseApplicationId = Guid.Empty },
            "connection" => f.Request with { ConnectionId = Guid.Empty },
            "version" => f.Request with { ConnectionVersionId = Guid.Empty },
            "role" => f.Request with { InitialRoleId = Guid.Empty },
            "empty-reason" => f.Request with { Reason = "  " },
            "control-reason" => f.Request with { Reason = "bad\nreason" },
            "long-reason" => f.Request with { Reason = new string('r', 401) },
            _ => f.Request
        };
        await f.Denied(400, () => f.Service.ApproveAsync(f.Target,
            field == "source" ? Guid.Empty : f.SourceId, request));
        Assert.Equal(0, f.Preview.Calls);
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task View_permission_alone_cannot_read_or_approve_source_configuration()
    {
        await using var f = await Fixture.Create();
        await f.RemoveManage();
        await f.Denied(403, () => f.Approve());
        await f.Denied(403, () => f.Service.ListAsync(f.Target));
        Assert.Equal(0, f.Preview.Calls);
    }

    [Fact]
    public async Task Foreign_target_and_foreign_source_are_not_disclosed()
    {
        await using var f = await Fixture.Create();
        await f.Approve();
        await f.Denied(403, () => f.Service.GetAsync(new("Organization", f.Other.Id), f.SourceId));
        await f.Denied(404, () => f.Service.GetAsync(f.Target, Guid.NewGuid()));
        await f.Denied(404, () => f.Service.HistoryAsync(f.Target, Guid.NewGuid()));
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("disabled")]
    public async Task Identity_authority_must_belong_to_the_active_target(string mode)
    {
        await using var f = await Fixture.Create();
        var request = f.Request;
        if (mode == "disabled") f.Provider.IsEnabled = false;
        else {
            var foreign = new OrganizationIdentityProvider {
                Organization = f.Other, OrganizationId = f.Other.Id,
                ProviderType = IdentityProviderType.MicrosoftEntra,
                Issuer = f.Provider.Issuer, ExternalTenantId = f.Provider.ExternalTenantId
            };
            f.Db.OrganizationIdentityProviders.Add(foreign);
            request = request with { IdentityProviderId = foreign.Id };
        }
        await f.Db.SaveChangesAsync();
        await f.Denied(403, () => f.Service.ApproveAsync(f.Target, f.SourceId, request));
        await f.NoSourceWrites();
    }

    [Theory]
    [InlineData("target")]
    [InlineData("tenant")]
    [InlineData("version")]
    public async Task Connection_must_match_the_approved_target_and_identity(string mode)
    {
        await using var f = await Fixture.Create();
        f.Connections.Value = mode switch {
            "target" => f.Connections.Value with { TargetOrganizationId = f.Other.Id },
            "tenant" => f.Connections.Value with { DirectoryTenantId = Guid.NewGuid() },
            _ => f.Connections.Value with { ConnectionVersionId = Guid.NewGuid() }
        };
        await f.Denied(403, () => f.Approve());
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Repeated_operation_returns_its_receipt_without_duplicate_audit_or_preview()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        f.Preview.Fail = true;
        var again = await f.Approve();
        Assert.True(again.WasReplay);
        Assert.Equal(first.AppliedVersion.Id, again.AppliedVersion.Id);
        Assert.Equal(1, f.Preview.Calls);
        Assert.Equal(1, await f.Db.SecurityAuditEvents.CountAsync());
    }

    [Fact]
    public async Task Reusing_an_operation_identity_for_different_input_is_rejected()
    {
        await using var f = await Fixture.Create();
        await f.Approve();
        await f.Denied(409, () => f.Service.ApproveAsync(f.Target, f.SourceId,
            f.Request with { Reason = "Different authorization" }));
        Assert.Equal(1, await f.Db.ApplicationUserSyncSourceVersions.CountAsync());
    }

    [Fact]
    public async Task Replaying_an_old_approval_never_reenables_a_disabled_source()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        await f.Disable(first);
        var replay = await f.Approve();
        Assert.True(replay.WasReplay);
        Assert.Equal(1, replay.AppliedVersion.VersionNumber);
        Assert.Equal(2, replay.Source.CurrentVersionNumber);
        Assert.Equal("Disabled", replay.Source.ConfigurationStatus);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Updating_requires_the_exact_current_concurrency_token(bool stale)
    {
        await using var f = await Fixture.Create();
        await f.Approve();
        await f.Denied(409, () => f.Service.ApproveAsync(f.Target, f.SourceId,
            f.Request with { IdempotencyKey = Guid.NewGuid(),
                ExpectedConcurrencyToken = stale ? Guid.NewGuid() : null }));
        Assert.Equal(1, f.Preview.Calls);
    }

    [Fact]
    public async Task Source_authority_and_application_identity_cannot_be_reassigned()
    {
        await using var f = await Fixture.Create();
        var saved = await f.Approve();
        await f.Denied(409, () => f.Service.ApproveAsync(f.Target, f.SourceId,
            f.Update(saved) with { EnterpriseApplicationId = Guid.NewGuid() }));
        await f.Denied(409, () => f.Service.ApproveAsync(f.Target, f.SourceId,
            f.Update(saved) with { IdentityProviderId = Guid.NewGuid() }));
    }

    [Fact]
    public async Task Approved_edits_append_versions_and_rotate_the_concurrency_token()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        var second = await f.Service.ApproveAsync(f.Target, f.SourceId, f.Update(first));
        Assert.Equal(2, second.Source.CurrentVersionNumber);
        Assert.NotEqual(first.Source.ConcurrencyToken, second.Source.ConcurrencyToken);
        var firstStored = await f.Db.ApplicationUserSyncSourceVersions.AsNoTracking()
            .SingleAsync(value => value.Id == first.AppliedVersion.Id);
        Assert.Equal(first.AppliedVersion.Reason, firstStored.Reason);
        Assert.Equal(2, await f.Db.SecurityAuditEvents.CountAsync());
    }

    [Fact]
    public async Task Version_history_uses_a_strict_descending_cursor()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        var second = await f.Service.ApproveAsync(f.Target, f.SourceId, f.Update(first));
        await f.Disable(second);
        var page = await f.Service.HistoryAsync(f.Target, f.SourceId, take: 2);
        Assert.Equal(new[] { 3, 2 }, page.Items.Select(value => value.VersionNumber));
        Assert.Equal(2, page.NextBeforeVersion);
        var next = await f.Service.HistoryAsync(f.Target, f.SourceId, page.NextBeforeVersion, 2);
        Assert.Equal(1, Assert.Single(next.Items).VersionNumber);
        Assert.Null(next.NextBeforeVersion);
    }

    [Fact]
    public async Task Local_disable_does_not_require_a_working_provider_or_connection()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        f.Provider.IsEnabled = false;
        await f.Db.SaveChangesAsync();
        f.Preview.Fail = true;
        f.Connections.Fail = true;
        var disabled = await f.Disable(first);
        Assert.Equal("Disabled", disabled.Source.ConfigurationStatus);
        Assert.Equal(first.AppliedVersion.AssignmentPreviewCompletedAtUtc,
            disabled.AppliedVersion.AssignmentPreviewCompletedAtUtc);
        Assert.Equal(1, f.Preview.Calls);
        Assert.Equal("users.sync-source.disabled",
            (await f.Db.SecurityAuditEvents.OrderBy(value => value.OccurredAtUtc).LastAsync()).EventType);
        Assert.Equal(1, await f.Db.OrganizationMemberships.CountAsync());
    }

    [Fact]
    public async Task Disable_replay_is_idempotent_but_a_second_new_disable_is_a_conflict()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        var request = new DisableApplicationUserSyncSourceRequest(Guid.NewGuid(),
            first.Source.ConcurrencyToken, "Pause the approved source.");
        var disabled = await f.Service.DisableAsync(f.Target, f.SourceId, request);
        Assert.True((await f.Service.DisableAsync(f.Target, f.SourceId, request)).WasReplay);
        await f.Denied(409, () => f.Service.DisableAsync(f.Target, f.SourceId,
            request with { IdempotencyKey = Guid.NewGuid(), ExpectedConcurrencyToken = disabled.Source.ConcurrencyToken }));
        Assert.Equal(2, await f.Db.SecurityAuditEvents.CountAsync());
    }

    [Fact]
    public async Task Disable_still_requires_current_management_authority()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        await f.RemoveManage();
        await f.Denied(403, () => f.Disable(first));
        Assert.True((await f.Db.ApplicationUserSyncSourceVersions.SingleAsync()).IsEnabled);
    }

    [Fact]
    public async Task Global_or_foreign_role_ids_are_not_valid_initial_roles()
    {
        await using var f = await Fixture.Create();
        var role = new ArtyRole { Name = "Unassigned global role", Scope = "Organization" };
        f.Db.ArtyRoles.Add(role);
        await f.Db.SaveChangesAsync();
        await f.Denied(403, () => f.Service.ApproveAsync(f.Target, f.SourceId,
            f.Request with { InitialRoleId = role.Id }));
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Initial_role_cannot_exceed_the_callers_current_permissions()
    {
        await using var f = await Fixture.Create();
        var role = await f.AddTargetRole(ArtyPermissions.Work.View);
        await f.Denied(403, () => f.Service.ApproveAsync(f.Target, f.SourceId,
            f.Request with { InitialRoleId = role.Id }));
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Unknown_role_permissions_are_rejected_instead_of_silently_dropped()
    {
        await using var f = await Fixture.Create();
        var role = await f.AddTargetRole("unknown.permission");
        await f.Denied(409, () => f.Service.ApproveAsync(f.Target, f.SourceId,
            f.Request with { InitialRoleId = role.Id }));
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Role_changes_during_external_preview_invalidate_the_approval()
    {
        await using var f = await Fixture.Create();
        f.Preview.During = async () => { f.Role.Name = "Changed role"; await f.Db.SaveChangesAsync(); };
        await f.Denied(409, () => f.Approve());
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Authority_changes_during_external_preview_invalidate_the_approval()
    {
        await using var f = await Fixture.Create();
        f.Preview.During = async () => { f.Provider.UpdatedAtUtc = DateTime.UtcNow; await f.Db.SaveChangesAsync(); };
        await f.Denied(409, () => f.Approve());
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Revoked_caller_cannot_commit_after_a_successful_remote_preview()
    {
        await using var f = await Fixture.Create();
        f.Preview.During = f.RemoveManage;
        await f.Denied(403, () => f.Approve());
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Changed_connection_fingerprint_cannot_be_approved()
    {
        await using var f = await Fixture.Create();
        f.Preview.During = () => {
            f.Connections.Value = f.Connections.Value with { ConnectionFingerprint = "changed" };
            return Task.CompletedTask;
        };
        await f.Denied(409, () => f.Approve());
        await f.NoSourceWrites();
    }

    [Theory]
    [InlineData("application-disabled")]
    [InlineData("target")]
    [InlineData("version")]
    [InlineData("stale")]
    public async Task Unverified_preview_results_never_authorize_a_write(string mode)
    {
        await using var f = await Fixture.Create();
        f.Preview.Transform = result => mode switch {
            "application-disabled" => result with { ApplicationEnabled = false },
            "target" => result with { TargetId = f.Other.Id },
            "version" => result with { ConnectionVersionId = Guid.NewGuid() },
            _ => result with { StartedAtUtc = DateTime.UtcNow.AddHours(-1), CompletedAtUtc = DateTime.UtcNow.AddHours(-1) }
        };
        await f.Denied(409, () => f.Approve());
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Failed_preview_does_not_persist_configuration_or_a_success_audit()
    {
        await using var f = await Fixture.Create();
        f.Preview.Fail = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Approve());
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task Cancelled_preview_does_not_persist_configuration()
    {
        await using var f = await Fixture.Create();
        using var cancellation = new CancellationTokenSource();
        f.Preview.During = () => { cancellation.Cancel(); return Task.CompletedTask; };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            f.Service.ApproveAsync(f.Target, f.SourceId, f.Request, cancellation.Token));
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task A_competing_update_during_preview_causes_a_concurrency_conflict()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        f.Preview.During = async () => {
            var row = await f.Db.ApplicationUserSyncSources.SingleAsync();
            row.ConcurrencyToken = Guid.NewGuid();
            await f.Db.SaveChangesAsync();
        };
        await f.Denied(409, () => f.Service.ApproveAsync(f.Target, f.SourceId, f.Update(first)));
        Assert.Equal(1, await f.Db.ApplicationUserSyncSourceVersions.CountAsync());
    }

    [Fact]
    public async Task Duplicate_sources_for_the_same_target_authority_and_application_are_rejected()
    {
        await using var f = await Fixture.Create();
        await f.Approve();
        await f.Denied(409, () => f.Service.ApproveAsync(f.Target, Guid.NewGuid(),
            f.Request with { IdempotencyKey = Guid.NewGuid() }));
        Assert.Equal(1, f.Preview.Calls);
    }

    [Fact]
    public async Task Saving_a_source_does_not_commit_unrelated_tracked_changes()
    {
        await using var f = await Fixture.Create();
        f.Actor.DisplayName = "Pending unrelated edit";
        await f.Denied(409, () => f.Approve());
        Assert.Equal("Admin", (await f.Db.Users.AsNoTracking().SingleAsync()).DisplayName);
        await f.NoSourceWrites();
    }

    [Fact]
    public async Task A_persistence_failure_never_leaves_a_success_audit_or_approved_source()
    {
        await using var f = await Fixture.Create();
        f.Fault.Enabled = true;
        await Assert.ThrowsAsync<DbUpdateException>(() => f.Approve());
        await f.NoSourceWrites();
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Model_and_routes_enforce_scope_immutability_and_management_permissions()
    {
        await using var f = await Fixture.Create();
        var type = f.Db.Model.FindEntityType(typeof(ApplicationUserSyncSourceVersion))!;
        Assert.Contains(type.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(value => value.Name).SequenceEqual(new[] { "SourceId", "VersionNumber" }));
        Assert.Contains(type.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(value => value.Name).SequenceEqual(new[] { "SourceId", "IdempotencyKey" }));
        Assert.Contains(type.GetForeignKeys(), key =>
            key.PrincipalEntityType.ClrType == typeof(ApplicationUserSyncSource) &&
            key.Properties.Select(value => value.Name).SequenceEqual(new[] { "TargetOrganizationId", "SourceId" }));
        Assert.All(type.GetProperties().Where(property => !property.IsPrimaryKey()),
            property => Assert.Equal(PropertySaveBehavior.Throw, property.GetAfterSaveBehavior()));
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddSingleton(f.Service);
        await using var app = builder.Build();
        app.MapApplicationUserSyncSourceEndpoints();
        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(value => value.Endpoints).ToArray();
        Assert.Equal(5, endpoints.Length);
        foreach (var endpoint in endpoints)
        {
            var authorization = endpoint.Metadata.OfType<IAuthorizeData>().ToArray();
            Assert.Contains(authorization, value => value.Policy == ArtyPermissions.Users.View);
            Assert.Contains(authorization, value => value.Policy == ArtyPermissions.Users.Manage);
            Assert.DoesNotContain(endpoint.Metadata, value => value is IAllowAnonymous);
        }
    }

    [Fact]
    public async Task Updating_an_approved_snapshot_is_rejected_by_the_persistence_model()
    {
        await using var f = await Fixture.Create();
        await f.Approve();
        var version = await f.Db.ApplicationUserSyncSourceVersions.SingleAsync();
        version.Reason = "Attempted rewrite";
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Provider_self_is_not_a_substitute_for_an_organization_context()
    {
        await using var f = await Fixture.Create();
        await f.Denied(403, () => f.Service.ApproveAsync(new("ProviderSelf", f.Target.Id), f.SourceId, f.Request));
        f.AddPermission(f.Role, ArtyPermissions.ProviderOperations.View);
        await f.Db.SaveChangesAsync();
        var result = await f.Service.ApproveAsync(new("ProviderSelf", f.Target.Id), f.SourceId, f.Request);
        Assert.Equal("ProviderSelf", result.Source.TargetKind);
        Assert.Equal(f.Target.Id, result.Source.TargetId);
    }

    [Fact]
    public async Task Delegation_cannot_supply_an_initial_role_permission_missing_from_the_actor_membership()
    {
        await using var f = await Fixture.Create();
        await f.Delegate();
        var role = await f.AddTargetRole(ArtyPermissions.Work.View);
        await f.Denied(403, () => f.Service.ApproveAsync(f.Target, f.SourceId,
            f.Request with { InitialRoleId = role.Id }));
        Assert.Equal(0, f.Preview.Calls);
        await f.NoSourceWrites();
    }

    [Fact]
    public void Generated_migration_is_additive_and_limited_to_approved_source_storage()
    {
        var type = Assert.Single(typeof(ArtyDbContext).Assembly.GetTypes(), candidate =>
            typeof(Migration).IsAssignableFrom(candidate) &&
            candidate.GetCustomAttribute<MigrationAttribute>()?.Id
                .EndsWith("_Step240OBR10ApplicationUserSyncSources", StringComparison.Ordinal) == true);
        var migration = (Migration)Activator.CreateInstance(type)!;
        var operations = migration.UpOperations;
        var newTables = new[] { "application_user_sync_sources", "application_user_sync_source_versions" };
        Assert.Equal(newTables.OrderBy(value => value),
            operations.OfType<CreateTableOperation>().Select(value => value.Name).OrderBy(value => value));
        Assert.All(operations, operation => {
            var permitted = operation switch {
                CreateTableOperation table => newTables.Contains(table.Name),
                CreateIndexOperation index => newTables.Contains(index.Table),
                AddUniqueConstraintOperation key =>
                    key.Table == "organization_identity_providers" &&
                    key.Columns.SequenceEqual(new[] { "OrganizationId", "Id" }),
                _ => false
            };
            Assert.True(permitted, $"Unexpected migration operation: {operation.GetType().Name}");
            Assert.False(operation.IsDestructiveChange);
        });
        Assert.Single(operations.OfType<AddUniqueConstraintOperation>());
    }

    [Fact]
    public async Task Reenabling_requires_a_new_successful_server_preview()
    {
        await using var f = await Fixture.Create();
        var first = await f.Approve();
        var disabled = await f.Disable(first);
        f.Preview.Fail = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            f.Service.ApproveAsync(f.Target, f.SourceId, f.Update(disabled)));
        Assert.Equal("Disabled", (await f.Service.GetAsync(f.Target, f.SourceId)).ConfigurationStatus);
        Assert.Equal(2, await f.Db.ApplicationUserSyncSourceVersions.CountAsync());
        f.Preview.Fail = false;
        var enabled = await f.Service.ApproveAsync(f.Target, f.SourceId, f.Update(disabled));
        Assert.Equal("Approved", enabled.Source.ConfigurationStatus);
        Assert.Equal(3, enabled.Source.CurrentVersionNumber);
    }

    private sealed class FaultInterceptor : SaveChangesInterceptor
    {
        public bool Enabled { get; set; }
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default) =>
            Enabled ? throw new DbUpdateException("Synthetic failure before persistence.")
                : base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private sealed class Accessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; } = new DefaultHttpContext();
    }

    private sealed class Preview : IApplicationUserSyncPreviewService
    {
        public int Calls { get; private set; }
        public bool Fail { get; set; }
        public Func<Task>? During { get; set; }
        public Func<ApplicationUserSyncPreviewResult, ApplicationUserSyncPreviewResult>? Transform { get; set; }
        public async Task<ApplicationUserSyncPreviewResult> PreviewAsync(
            ApplicationUserDirectoryTarget target, ApplicationUserSyncPreviewRequest request,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Fail) throw new InvalidOperationException("Synthetic preview failure.");
            var started = DateTime.UtcNow;
            if (During is not null) await During();
            cancellationToken.ThrowIfCancellationRequested();
            var value = new ApplicationUserSyncPreviewResult(target.Kind, target.Id,
                request.IdentityProviderId, request.EnterpriseApplicationId, Guid.NewGuid(),
                "Arty enterprise application", true, true, request.ConnectionId,
                request.ConnectionVersionId, started, DateTime.UtcNow, 2, 0, 0,
                Array.Empty<ApplicationUserSyncPreviewItem>());
            return Transform?.Invoke(value) ?? value;
        }

        public Task<ApplicationUserSyncPreviewResult> PreviewScheduledAsync(
            ApplicationUserDirectoryTarget target,
            ApplicationUserSyncPreviewRequest request,
            CancellationToken cancellationToken = default) =>
            PreviewAsync(
                target,
                request,
                cancellationToken);
    }

    private sealed class Connections : IApplicationUserSyncConnectionResolver
    {
        public required ComplianceMicrosoftResolvedConnection Value { get; set; }
        public bool Fail { get; set; }
        public Task<ComplianceMicrosoftResolvedConnection> ResolveAsync(
            Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId, CancellationToken cancellationToken) =>
            Fail ? throw new InvalidOperationException("Synthetic connection failure.") : Task.FromResult(Value);

        public Task<ComplianceMicrosoftResolvedConnection>
            ResolveForScheduledSynchronizationAsync(
                Guid targetOrganizationId,
                Guid connectionId,
                Guid connectionVersionId,
                CancellationToken cancellationToken) =>
            ResolveAsync(
                targetOrganizationId,
                connectionId,
                connectionVersionId,
                cancellationToken);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public ArtyDbContext Db { get; }
        public FaultInterceptor Fault { get; } = new();
        public Organization Organization { get; } = new() { Name = "Organization", Slug = "own" };
        public Organization Other { get; } = new() { Name = "Other", Slug = "other" };
        public User Actor { get; } = new() { Id = Guid.NewGuid().ToString(), DisplayName = "Admin" };
        public ArtyRole Role { get; } = new() { Name = "User administrator", Scope = "Organization" };
        public OrganizationIdentityProvider Provider { get; private set; }
        public Preview Preview { get; } = new();
        public Connections Connections { get; }
        public ApplicationUserSyncSourceService Service { get; }
        public ApplicationUserDirectoryTarget Target { get; private set; }
        public Guid SourceId { get; } = Guid.NewGuid();
        public ApproveApplicationUserSyncSourceRequest Request { get; private set; }
        private readonly Accessor _accessor = new();

        private Fixture()
        {
            Db = new(new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(Fault).Options);
            var tenantId = Guid.NewGuid();
            Connections = new() { Value = new(Guid.NewGuid(), Guid.NewGuid(), Organization.Id, 1,
                "Commercial", "ApplicationOAuth", "published-fingerprint",
                new Uri("https://graph.microsoft.com"), new Uri("https://login.microsoftonline.com"),
                tenantId, Guid.NewGuid(), "secretref:test:opaque",
                new[] { "graph.microsoft.com", "login.microsoftonline.com" },
                new[] { "Application.Read.All", "GroupMember.Read.All", "User.Read.All" }) };
            Target = new("Organization", Organization.Id);
            Provider = new() { Organization = Organization, OrganizationId = Organization.Id,
                ProviderType = IdentityProviderType.MicrosoftEntra,
                ExternalTenantId = tenantId.ToString("D"),
                Issuer = $"https://login.microsoftonline.com/{tenantId:D}/v2.0" };
            Db.AddRange(Organization, Other, Actor, Role, Provider, new OrganizationMembership {
                User = Actor, UserId = Actor.Id, Organization = Organization, OrganizationId = Organization.Id,
                Role = Role, RoleId = Role.Id
            });
            AddPermission(Role, ArtyPermissions.Users.View);
            AddPermission(Role, ArtyPermissions.Users.Manage);
            SetContext(Organization.Id, AccessPath.DirectMember);
            Service = new(Db, new(Db, new HttpCurrentSecurityContext(_accessor, Db)), Preview, Connections);
            Request = new(Guid.NewGuid(), null, Provider.Id, Guid.NewGuid(),
                Connections.Value.ConnectionId, Connections.Value.ConnectionVersionId, Role.Id,
                "Approve the explicitly selected application source.");
        }

        public static async Task<Fixture> Create()
        {
            var value = new Fixture();
            await value.Db.SaveChangesAsync();
            Assert.NotNull(await new HttpCurrentSecurityContext(value._accessor, value.Db).GetCurrentAsync());
            return value;
        }

        public Task<ApplicationUserSyncSourceChangeResult> Approve() =>
            Service.ApproveAsync(Target, SourceId, Request);

        public ApproveApplicationUserSyncSourceRequest Update(ApplicationUserSyncSourceChangeResult result) =>
            Request with { IdempotencyKey = Guid.NewGuid(),
                ExpectedConcurrencyToken = result.Source.ConcurrencyToken, Reason = "Approve updated configuration." };

        public Task<ApplicationUserSyncSourceChangeResult> Disable(ApplicationUserSyncSourceChangeResult result) =>
            Service.DisableAsync(Target, SourceId, new(Guid.NewGuid(), result.Source.ConcurrencyToken,
                "Pause the source without changing application access."));

        public async Task NoSourceWrites()
        {
            Assert.Empty(await Db.ApplicationUserSyncSources.AsNoTracking().ToArrayAsync());
            Assert.Empty(await Db.ApplicationUserSyncSourceVersions.AsNoTracking().ToArrayAsync());
            Assert.Empty(await Db.SecurityAuditEvents.AsNoTracking().ToArrayAsync());
        }

        public async Task Denied(int status, Func<Task> action)
        {
            var exception = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(action);
            Assert.Equal(status, exception.StatusCode);
        }

        public void AddPermission(ArtyRole role, string key)
        {
            var permission = Db.Permissions.Local.SingleOrDefault(value => value.Name == key) ??
                new Permission { Name = key, Module = "test", Description = key };
            Db.RolePermissions.Add(new RolePermission { Role = role, RoleId = role.Id,
                Permission = permission, PermissionId = permission.Id });
        }

        public async Task RemoveManage()
        {
            Db.RolePermissions.RemoveRange(Db.RolePermissions.Where(value =>
                value.RoleId == Role.Id && value.Permission.Name == ArtyPermissions.Users.Manage));
            await Db.SaveChangesAsync();
        }

        public async Task<ArtyRole> AddTargetRole(string permission)
        {
            var role = new ArtyRole { Name = "Target role " + Guid.NewGuid().ToString("N"), Scope = "Organization" };
            var user = new User { Id = Guid.NewGuid().ToString(), DisplayName = "Member" };
            Db.AddRange(role, user, new OrganizationMembership { User = user, UserId = user.Id,
                OrganizationId = Target.Id, Role = role, RoleId = role.Id });
            AddPermission(role, permission);
            await Db.SaveChangesAsync();
            return role;
        }

        private void SetContext(Guid target, AccessPath path, Guid? grant = null)
        {
            var claims = new List<Claim> {
                new(ClaimTypes.NameIdentifier, Actor.Id),
                new("targetOrganizationId", target.ToString()), new("accessPath", path.ToString())
            };
            if (grant.HasValue) claims.Add(new("accessGrantId", grant.Value.ToString()));
            _accessor.HttpContext!.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        }

        public async Task Delegate()
        {
            var role = new ArtyRole { Name = "Delegated manager", Scope = "Organization" };
            AddPermission(role, ArtyPermissions.Users.View);
            AddPermission(role, ArtyPermissions.Users.Manage);
            AddPermission(role, ArtyPermissions.Work.View);
            var relationship = new OrganizationRelationship {
                SourceOrganization = Organization, SourceOrganizationId = Organization.Id,
                TargetOrganization = Other, TargetOrganizationId = Other.Id,
                RelationshipType = OrganizationRelationshipType.ProviderClient };
            var grant = new ThirdPartyAccessGrant {
                User = Actor, UserId = Actor.Id,
                TargetOrganization = Other, TargetOrganizationId = Other.Id,
                ActorOrganization = Organization, ActorOrganizationId = Organization.Id,
                OrganizationRelationship = relationship, OrganizationRelationshipId = relationship.Id,
                Role = role, RoleId = role.Id, AccessPath = AccessPath.ProviderDelegated };
            Db.AddRange(role, relationship, grant);
            // Use a distinct customer authority; do not change a persisted principal key.
            Provider = new OrganizationIdentityProvider {
                Organization = Other, OrganizationId = Other.Id,
                ProviderType = IdentityProviderType.MicrosoftEntra,
                Issuer = Provider.Issuer, ExternalTenantId = Provider.ExternalTenantId
            };
            Db.OrganizationIdentityProviders.Add(Provider);
            Request = Request with { IdentityProviderId = Provider.Id };
            await Db.SaveChangesAsync();
            Target = new("Organization", Other.Id);
            Connections.Value = Connections.Value with { TargetOrganizationId = Other.Id };
            SetContext(Other.Id, AccessPath.ProviderDelegated, grant.Id);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
