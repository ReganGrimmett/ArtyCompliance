using System.Net;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Administration;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Api.Services.Security;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Arty.Api.Tests.Administration;

public sealed class ApplicationUserSyncPreviewTests
{
    [Fact]
    public async Task Reads_direct_assignment_with_opaque_assignment_id()
    {
        var f = new GraphFixture();
        var result = await f.Run();
        var user = Assert.Single(result.Users);
        Assert.Equal(f.UserId, user.ObjectId);
        Assert.Equal("opaque-assignment-id", Assert.Single(user.Origins).AssignmentId);
        Assert.Equal(3, result.PagesRead);
        Assert.DoesNotContain(f.Requests, uri => uri.AbsolutePath.Contains("delta", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Keeps_collector_client_separate_from_enterprise_application()
    {
        var f = new GraphFixture();
        Assert.NotEqual(f.ApplicationId, f.Connection.ClientId);
        var result = await f.Run();
        Assert.Equal(f.ApplicationId, result.ApplicationId);
        Assert.Contains(f.ApplicationId.ToString("D"),
            Uri.UnescapeDataString(f.Requests[0].Query), StringComparison.Ordinal);
        Assert.DoesNotContain(f.Connection.ClientId.ToString("D"),
            Uri.UnescapeDataString(f.Requests[0].Query), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Expands_only_direct_users_of_an_assigned_group()
    {
        var f = new GraphFixture();
        f.Assignments.Clear();
        f.Assignments.Add(f.Assignment("group-access", f.GroupId, "Group"));
        var nested = Guid.NewGuid();
        f.Members[f.GroupId] = [
            GraphFixture.Member(f.UserId, "#microsoft.graph.user"),
            GraphFixture.Member(nested, "#microsoft.graph.group")
        ];
        var result = await f.Run();
        Assert.Equal(f.GroupId, Assert.Single(Assert.Single(result.Users).Origins).AssignedGroupId);
        Assert.Equal(1, result.IgnoredNonUserGroupMembers);
        Assert.DoesNotContain(f.Requests, uri => uri.AbsolutePath.Contains(nested.ToString("D"), StringComparison.Ordinal));
        Assert.DoesNotContain(f.Requests, uri => uri.AbsolutePath.Contains("transitive", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Merges_direct_and_group_origins_without_duplicate_users()
    {
        var f = new GraphFixture();
        f.Assignments.Add(f.Assignment("group-access", f.GroupId, "Group"));
        f.Members[f.GroupId] = [GraphFixture.Member(f.UserId, "#microsoft.graph.user")];
        var result = await f.Run();
        Assert.Equal(2, Assert.Single(result.Users).Origins.Count);
    }

    [Fact]
    public async Task Reads_each_assigned_group_only_once_for_multiple_roles()
    {
        var f = new GraphFixture();
        f.Assignments.Clear();
        f.Assignments.Add(f.Assignment("group-one", f.GroupId, "Group"));
        f.Assignments.Add(f.Assignment("group-two", f.GroupId, "Group"));
        f.Members[f.GroupId] = [GraphFixture.Member(f.UserId, "#microsoft.graph.user")];
        var result = await f.Run();
        Assert.Equal(2, Assert.Single(result.Users).Origins.Count);
        Assert.Single(f.Requests, uri => uri.AbsolutePath.EndsWith("/members", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Does_not_provision_service_principals_as_people()
    {
        var f = new GraphFixture();
        f.Assignments.Clear();
        f.Assignments.Add(f.Assignment("workload", Guid.NewGuid(), "ServicePrincipal"));
        var result = await f.Run();
        Assert.Empty(result.Users);
        Assert.Equal(1, result.IgnoredServicePrincipalAssignments);
        Assert.Equal(2, result.PagesRead);
    }

    [Fact]
    public async Task Supports_default_application_access_without_mapping_it_to_an_Arty_role()
    {
        var f = new GraphFixture();
        f.Assignments[0] = f.Assignment("default", f.UserId, "User", Guid.Empty);
        var origin = Assert.Single(Assert.Single((await f.Run()).Users).Origins);
        Assert.Equal(Guid.Empty, origin.ApplicationRoleId);
        Assert.Equal("Default application access", origin.ApplicationRoleName);
        Assert.Null(origin.ApplicationRoleValue);
    }

    [Fact]
    public async Task Retains_disabled_directory_account_and_application_status()
    {
        var f = new GraphFixture();
        f.Profiles[0] = GraphFixture.Change(f.Profiles[0], "accountEnabled", false);
        f.Application = GraphFixture.Change(f.Application, "accountEnabled", false);
        f.Application = GraphFixture.Change(f.Application, "appRoleAssignmentRequired", false);
        var result = await f.Run();
        Assert.False(result.ApplicationEnabled);
        Assert.False(result.AssignmentRequired);
        Assert.False(Assert.Single(result.Users).AccountEnabled);
    }

    [Theory]
    [InlineData("accountEnabled")]
    [InlineData("id")]
    [InlineData("displayName")]
    public async Task Missing_required_user_data_is_not_treated_as_success(string field)
    {
        var f = new GraphFixture();
        f.Profiles[0] = GraphFixture.Remove(f.Profiles[0], field);
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() => f.Run());
        Assert.Equal("users.sync.preview.invalid_source", error.Code);
    }

    [Theory]
    [InlineData("unknown-principal")]
    [InlineData("wrong-resource")]
    [InlineData("unknown-role")]
    [InlineData("duplicate-assignment")]
    [InlineData("empty-assignment-id")]
    public async Task Rejects_invalid_assignment_authority(string mode)
    {
        var f = new GraphFixture();
        if (mode == "unknown-principal") f.Assignments[0] = f.Assignment("bad", f.UserId, "Alien");
        if (mode == "wrong-resource") f.Assignments[0] = GraphFixture.Change(f.Assignments[0], "resourceId", Guid.NewGuid());
        if (mode == "unknown-role") f.Assignments[0] = f.Assignment("bad", f.UserId, "User", Guid.NewGuid());
        if (mode == "duplicate-assignment") f.Assignments.Add(f.Assignments[0]);
        if (mode == "empty-assignment-id") f.Assignments[0] = f.Assignment("", f.UserId, "User");
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() => f.Run());
        Assert.Equal("users.sync.preview.invalid_source", error.Code);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("mismatched")]
    public async Task Requires_exactly_the_selected_enterprise_application(string mode)
    {
        var f = new GraphFixture();
        if (mode == "missing") f.Override = (uri, _) =>
            uri.AbsolutePath == "/v1.0/servicePrincipals" ? new([], null, null) : null;
        if (mode == "duplicate") f.Override = (uri, _) =>
            uri.AbsolutePath == "/v1.0/servicePrincipals" ? new([f.Application, f.Application], null, null) : null;
        if (mode == "mismatched") f.Application = GraphFixture.Change(f.Application, "appId", Guid.NewGuid());
        await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() => f.Run());
    }

    [Fact]
    public async Task Rejects_duplicate_security_properties_in_source_objects()
    {
        var f = new GraphFixture();
        using var duplicate = JsonDocument.Parse(
            f.Assignments[0].GetRawText().TrimEnd('}') + ",\"resourceId\":\"" + f.ServicePrincipalId + "\"}");
        f.Assignments[0] = duplicate.RootElement.Clone();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() => f.Run());
        Assert.Equal("users.sync.preview.invalid_source", error.Code);
    }

    [Theory]
    [InlineData("host")]
    [InlineData("http")]
    [InlineData("port")]
    [InlineData("fragment")]
    public async Task Rejects_continuations_outside_the_approved_graph_endpoint(string mode)
    {
        var f = new GraphFixture();
        var next = mode switch
        {
            "host" => new Uri("https://other.example/v1.0/servicePrincipals"),
            "http" => new Uri("http://graph.microsoft.com/v1.0/servicePrincipals"),
            "port" => new Uri("https://graph.microsoft.com:8443/v1.0/servicePrincipals"),
            _ => new Uri("https://graph.microsoft.com/v1.0/servicePrincipals#secret")
        };
        f.Override = (_, count) => count == 1 ? new([f.Application], next, null) : null;
        var error = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => f.Run());
        Assert.Equal("compliance.microsoft.graph.uri_denied", error.Code);
        Assert.Single(f.Requests);
    }

    [Theory]
    [InlineData("collection")]
    [InlineData("cycle")]
    [InlineData("delta")]
    public async Task Rejects_wrong_collection_cycles_and_delta_cursors(string mode)
    {
        var f = new GraphFixture();
        f.Override = (uri, count) => count == 1
            ? mode == "delta" ? new([f.Application], null, uri)
                : new([f.Application],
                    mode == "cycle" ? uri : new Uri("https://graph.microsoft.com/v1.0/users"), null)
            : null;
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() => f.Run());
        Assert.Equal("users.sync.preview.invalid_source", error.Code);
    }

    [Fact]
    public async Task Reads_all_assignment_pages_before_returning_people()
    {
        var f = new GraphFixture();
        var second = f.Assignment("second", f.UserId, "User");
        f.Override = (uri, _) => uri.AbsolutePath.EndsWith("/appRoleAssignedTo", StringComparison.Ordinal)
            ? uri.Query.Contains("skiptoken", StringComparison.Ordinal)
                ? new([second], null, null)
                : new([f.Assignments[0]], new Uri(uri.GetLeftPart(UriPartial.Path) + "?$skiptoken=second"), null)
            : null;
        Assert.Equal(2, Assert.Single((await f.Run()).Users).Origins.Count);
    }

    [Theory]
    [InlineData("page")]
    [InlineData("user")]
    [InlineData("assignment")]
    [InlineData("origin")]
    public async Task Enforces_resource_budgets_without_partial_success(string mode)
    {
        var f = new GraphFixture();
        var limits = new ApplicationUserSyncPreviewLimits();
        if (mode == "page") limits = limits with { MaximumPages = 1 };
        if (mode == "user")
        {
            limits = limits with { MaximumUsers = 1 };
            f.Assignments.Add(f.Assignment("two", Guid.NewGuid(), "User"));
        }
        if (mode == "assignment")
        {
            limits = limits with { MaximumAssignments = 1 };
            f.Assignments.Add(f.Assignment("two", f.UserId, "User"));
        }
        if (mode == "origin")
        {
            limits = limits with { MaximumOrigins = 1 };
            f.Assignments.Add(f.Assignment("two", f.UserId, "User"));
        }
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() => f.Run(limits));
        Assert.Equal("users.sync.preview.limit_exceeded", error.Code);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("extra")]
    [InlineData("duplicate")]
    public async Task User_profile_results_must_match_only_requested_object_ids(string mode)
    {
        var f = new GraphFixture();
        if (mode == "missing") f.Profiles.Clear();
        if (mode == "extra") f.Profiles[0] = GraphFixture.Change(f.Profiles[0], "id", Guid.NewGuid());
        if (mode == "duplicate") f.Profiles.Add(f.Profiles[0]);
        await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() => f.Run());
    }

    [Fact]
    public async Task Does_not_expand_groups_when_the_connection_did_not_approve_group_reads()
    {
        var f = new GraphFixture();
        f.Connection = f.Connection with { ApprovedScopes = ["Application.Read.All", "User.Read.All"] };
        f.Assignments.Add(f.Assignment("group", f.GroupId, "Group"));
        var error = await Assert.ThrowsAsync<ComplianceMicrosoftRuntimeException>(() => f.Run());
        Assert.Equal("compliance.microsoft.permission.not_approved", error.Code);
        Assert.DoesNotContain(f.Requests, uri => uri.AbsolutePath.EndsWith("/members", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cancellation_stops_before_the_first_remote_read()
    {
        var f = new GraphFixture();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Run(cancellationToken: cancellation.Token));
        Assert.Empty(f.Requests);
    }

    [Fact]
    public async Task Rechecks_authority_after_remote_read_before_consuming_results()
    {
        var f = new GraphFixture();
        var checks = 0;
        Task Verify(CancellationToken _) =>
            ++checks >= 2 ? Task.FromException(new UnauthorizedAccessException()) : Task.CompletedTask;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new ApplicationUserAssignmentReader(f).ReadAsync(f.Connection, f.Execution, f.ApplicationId, Verify));
        Assert.Single(f.Requests);
    }

    [Fact]
    public async Task Preview_uses_existing_target_identity_and_never_writes_users_or_roles()
    {
        await using var f = await ServiceFixture.Create();
        var canonicalId = await f.LinkIdentity(f.Graph.UserId, f.Organization);
        var identity = await f.Db.UserExternalIdentities.SingleAsync();
        identity.ExternalObjectId = identity.ExternalObjectId!.ToUpperInvariant();
        identity.ExternalTenantId = identity.ExternalTenantId!.ToUpperInvariant();
        await f.Db.SaveChangesAsync();
        var count = await f.Db.Users.CountAsync();
        var result = await f.Service.PreviewAsync(f.Target, f.Request);
        Assert.Equal(canonicalId, Assert.Single(result.Users).TargetUserId);
        Assert.Equal("ActiveTargetMember", result.Users[0].TargetDirectoryState);
        Assert.Equal("PreviewOnly", result.Mode);
        Assert.False(result.CanApply);
        Assert.False(result.ApplicationIdentitiesChanged);
        Assert.False(result.RoleAssignmentsChanged);
        Assert.False(result.IsTransactionalDirectorySnapshot);
        Assert.True(result.AllRequestedPagesRead);
        Assert.Equal(count, await f.Db.Users.CountAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Does_not_link_users_by_matching_email()
    {
        await using var f = await ServiceFixture.Create();
        await f.LinkIdentity(Guid.NewGuid(), f.Organization);
        var result = await f.Service.PreviewAsync(f.Target, f.Request);
        Assert.Null(Assert.Single(result.Users).TargetUserId);
        Assert.Equal("NoDirectTargetMembership", result.Users[0].TargetDirectoryState);
    }

    [Fact]
    public async Task Does_not_disclose_another_targets_canonical_user_id()
    {
        await using var f = await ServiceFixture.Create();
        await f.LinkIdentity(f.Graph.UserId, f.Other);
        var result = await f.Service.PreviewAsync(f.Target, f.Request);
        Assert.Null(Assert.Single(result.Users).TargetUserId);
    }

    [Fact]
    public async Task Preserves_locally_disabled_user_state_without_reenabling_it()
    {
        await using var f = await ServiceFixture.Create();
        var id = await f.LinkIdentity(f.Graph.UserId, f.Organization);
        (await f.Db.Users.SingleAsync(user => user.Id == id)).IsActive = false;
        await f.Db.SaveChangesAsync();
        var result = await f.Service.PreviewAsync(f.Target, f.Request);
        Assert.Equal("InactiveTargetMember", Assert.Single(result.Users).TargetDirectoryState);
        Assert.False((await f.Db.Users.SingleAsync(user => user.Id == id)).IsActive);
    }

    [Fact]
    public async Task View_permission_alone_cannot_execute_a_preview()
    {
        await using var f = await ServiceFixture.Create();
        f.Db.RolePermissions.RemoveRange(f.Db.RolePermissions.Where(
            value => value.Permission.Name == ArtyPermissions.Users.Manage));
        await f.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.PreviewAsync(f.Target, f.Request));
        Assert.Equal(403, error.StatusCode);
        Assert.Equal(0, f.Connections.Calls);
        Assert.Empty(f.Graph.Requests);
    }

    [Theory]
    [InlineData("IdentityProvider")]
    [InlineData("Application")]
    [InlineData("Connection")]
    [InlineData("Version")]
    public async Task Requires_all_explicit_source_identities(string field)
    {
        await using var f = await ServiceFixture.Create();
        var request = field switch
        {
            "IdentityProvider" => f.Request with { IdentityProviderId = Guid.Empty },
            "Application" => f.Request with { EnterpriseApplicationId = Guid.Empty },
            "Connection" => f.Request with { ConnectionId = Guid.Empty },
            _ => f.Request with { ConnectionVersionId = Guid.Empty }
        };
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.PreviewAsync(f.Target, request));
        Assert.Equal(400, error.StatusCode);
        Assert.Equal(0, f.Connections.Calls);
    }

    [Theory]
    [InlineData("target")]
    [InlineData("tenant")]
    [InlineData("version")]
    [InlineData("issuer")]
    public async Task Enforces_connection_and_identity_authority_before_remote_access(string field)
    {
        await using var f = await ServiceFixture.Create();
        if (field == "target") f.Connections.Value = f.Graph.Connection with { TargetOrganizationId = f.Other.Id };
        if (field == "tenant") f.Connections.Value = f.Graph.Connection with { DirectoryTenantId = Guid.NewGuid() };
        if (field == "version") f.Connections.Value = f.Graph.Connection with { ConnectionVersionId = Guid.NewGuid() };
        if (field == "issuer")
        {
            f.Provider.Issuer = "https://other.example/v2.0";
            await f.Db.SaveChangesAsync();
        }
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.PreviewAsync(f.Target, f.Request));
        Assert.Equal(403, error.StatusCode);
        Assert.Empty(f.Graph.Requests);
    }

    [Fact]
    public async Task Rejects_disabled_authority_without_resolving_a_connection()
    {
        await using var f = await ServiceFixture.Create();
        f.Provider.IsEnabled = false;
        await f.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.PreviewAsync(f.Target, f.Request));
        Assert.Equal(403, error.StatusCode);
        Assert.Equal(0, f.Connections.Calls);
    }

    [Fact]
    public async Task Rejects_an_authority_belonging_to_another_target()
    {
        await using var f = await ServiceFixture.Create();
        var foreign = new OrganizationIdentityProvider {
            OrganizationId = f.Other.Id, Organization = f.Other,
            ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = f.Provider.Issuer, ExternalTenantId = f.Provider.ExternalTenantId
        };
        f.Db.OrganizationIdentityProviders.Add(foreign);
        await f.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.PreviewAsync(f.Target, f.Request with { IdentityProviderId = foreign.Id }));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Revocation_during_remote_work_prevents_result_disclosure()
    {
        await using var f = await ServiceFixture.Create();
        f.Graph.AfterRead = async () =>
        {
            f.Actor.IsActive = false;
            await f.Db.SaveChangesAsync();
        };
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.PreviewAsync(f.Target, f.Request));
        Assert.Equal(403, error.StatusCode);
        Assert.Single(f.Graph.Requests);
    }

    [Fact]
    public async Task Connection_change_after_discovery_prevents_result_disclosure()
    {
        await using var f = await ServiceFixture.Create();
        f.Connections.ChangeOnSecondResolution = true;
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.PreviewAsync(f.Target, f.Request));
        Assert.Equal("users.sync.preview.connection_changed", error.Code);
    }

    [Fact]
    public async Task Provider_authority_change_after_discovery_prevents_result_disclosure()
    {
        await using var f = await ServiceFixture.Create();
        f.Graph.AfterRead = async () =>
        {
            f.Provider.IsEnabled = false;
            await f.Db.SaveChangesAsync();
        };
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.PreviewAsync(f.Target, f.Request));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Delegation_cannot_supply_management_missing_from_the_provider_membership()
    {
        await using var f = await ServiceFixture.Create();
        await f.DelegateActor(actorManage: false);
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Directory.RequireManagementAsync(new("Organization", f.Other.Id)));
        Assert.Equal("users.directory.actor_manage_denied", error.Code);
    }

    [Fact]
    public async Task Authorized_delegation_retains_the_explicit_client_target()
    {
        await using var f = await ServiceFixture.Create();
        await f.DelegateActor(actorManage: true);
        var current = await f.Directory.RequireManagementAsync(new("Organization", f.Other.Id));
        Assert.Equal(f.Other.Id, current.TargetOrganizationId);
        Assert.Equal(f.Organization.Id, current.ActorOrganizationId);
    }

    [Fact]
    public async Task Provider_self_requires_the_own_provider_membership()
    {
        await using var f = await ServiceFixture.Create();
        var target = new ApplicationUserDirectoryTarget("ProviderSelf", f.Organization.Id);
        await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Directory.RequireManagementAsync(target));
        f.AddPermission(f.Role, ArtyPermissions.ProviderOperations.View);
        await f.Db.SaveChangesAsync();
        Assert.Equal(f.Organization.Id,
            (await f.Directory.RequireManagementAsync(target)).TargetOrganizationId);
    }

    [Fact]
    public async Task Scheduled_preview_uses_server_owned_execution_without_interactive_user()
    {
        await using var f = await ServiceFixture.Create();

        f.ClearInteractiveContext();

        var result =
            await f.Service.PreviewScheduledAsync(
                f.Target,
                f.Request);

        Assert.Single(result.Users);
        Assert.Equal(0, f.Connections.InteractiveCalls);
        Assert.True(f.Connections.ScheduledCalls >= 2);
        Assert.NotEmpty(f.Graph.Executions);

        Assert.All(
            f.Graph.Executions,
            execution =>
            {
                Assert.Equal(
                    f.Organization.Id,
                    execution.TargetOrganizationId);

                Assert.Null(
                    execution.RequestedByUserId);

                Assert.Null(
                    execution.ActorOrganizationId);

                Assert.Equal(
                    "System",
                    execution.AccessPath);

                Assert.Equal(
                    "ScheduledEnterpriseApplicationSync",
                    execution.Designation);

                Assert.Null(
                    execution.AccessGrantId);
            });
    }

    [Fact]
    public async Task Reader_rejects_ambiguous_userless_execution_context()
    {
        var f =
            new GraphFixture();

        var execution =
            new ComplianceMicrosoftExecutionContext(
                f.Connection.TargetOrganizationId,
                null,
                null,
                null,
                null,
                null);

        var error =
            await Assert.ThrowsAsync<ApplicationUserDirectoryException>(
                () =>
                    new ApplicationUserAssignmentReader(f)
                        .ReadAsync(
                            f.Connection,
                            execution,
                            f.ApplicationId,
                            _ => Task.CompletedTask));

        Assert.Equal(
            "users.sync.preview.request_invalid",
            error.Code);

        Assert.Empty(
            f.Requests);
    }
    private sealed class GraphFixture : IApplicationUserAssignmentPages
    {
        public Guid ApplicationId { get; } = Guid.NewGuid();
        public Guid ServicePrincipalId { get; } = Guid.NewGuid();
        public Guid UserId { get; } = Guid.NewGuid();
        public Guid GroupId { get; } = Guid.NewGuid();
        public Guid RoleId { get; } = Guid.NewGuid();
        public JsonElement Application { get; set; }
        public List<JsonElement> Assignments { get; } = [];
        public List<JsonElement> Profiles { get; } = [];
        public Dictionary<Guid, JsonElement[]> Members { get; } = [];
        public List<Uri> Requests { get; } = [];
        public List<ComplianceMicrosoftExecutionContext> Executions { get; } = [];
        public Func<Uri, int, ComplianceMicrosoftGraphPage?>? Override { get; set; }
        public Func<Task>? AfterRead { get; set; }
        public ComplianceMicrosoftResolvedConnection Connection { get; set; }
        public ComplianceMicrosoftExecutionContext Execution => new(Connection.TargetOrganizationId,
            Guid.NewGuid(), Connection.TargetOrganizationId, "DirectMember", null, null);

        public GraphFixture()
        {
            Connection = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1,
                "Commercial", "ApplicationOAuth", "immutable-fingerprint",
                new("https://graph.microsoft.com"), new("https://login.microsoftonline.com"),
                Guid.NewGuid(), Guid.NewGuid(), "secretref:test",
                ["graph.microsoft.com", "login.microsoftonline.com"],
                ["Application.Read.All", "GroupMember.Read.All", "User.Read.All"]);
            Application = J(new {
                id = ServicePrincipalId, appId = ApplicationId, displayName = "Arty enterprise app",
                accountEnabled = true, appRoleAssignmentRequired = true,
                appRoles = new[] { new {
                    id = RoleId, displayName = "Application member", value = "Member",
                    isEnabled = true, allowedMemberTypes = new[] { "User" }
                } }
            });
            Assignments.Add(Assignment("opaque-assignment-id", UserId, "User"));
            Profiles.Add(J(new {
                id = UserId, displayName = "Assigned person", mail = "person@example.test",
                userPrincipalName = "person@example.test", accountEnabled = true
            }));
        }

        public JsonElement Assignment(string id, Guid principal, string type, Guid? roleId = null) =>
            J(new { id, resourceId = ServicePrincipalId, principalId = principal,
                principalType = type, principalDisplayName = "Assigned group", appRoleId = roleId ?? RoleId });

        public static JsonElement Member(Guid id, string type) =>
            J(new Dictionary<string, object> { ["id"] = id, ["@odata.type"] = type });
        public static JsonElement J(object value) => JsonSerializer.SerializeToElement(value);
        public static JsonElement Change(JsonElement original, string name, object value)
        {
            var node = JsonNode.Parse(original.GetRawText())!.AsObject();
            node[name] = JsonSerializer.SerializeToNode(value);
            return JsonSerializer.SerializeToElement(node);
        }
        public static JsonElement Remove(JsonElement original, string name)
        {
            var node = JsonNode.Parse(original.GetRawText())!.AsObject();
            node.Remove(name);
            return JsonSerializer.SerializeToElement(node);
        }

        public Task<ApplicationUserAssignmentSnapshot> Run(
            ApplicationUserSyncPreviewLimits? limits = null,
            CancellationToken cancellationToken = default) =>
            new ApplicationUserAssignmentReader(this, limits).ReadAsync(
                Connection, Execution, ApplicationId, _ => Task.CompletedTask, cancellationToken);

        public async Task<ComplianceMicrosoftGraphPage> ReadAsync(
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> permissions, ComplianceMicrosoftExecutionContext execution,
            Uri uri, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(uri);
            Executions.Add(execution);
            var page = Override?.Invoke(uri, Requests.Count);
            if (page is null)
            {
                if (uri.AbsolutePath == "/v1.0/servicePrincipals")
                    page = new([Application], null, null);
                else if (uri.AbsolutePath.EndsWith("/appRoleAssignedTo", StringComparison.Ordinal))
                    page = new(Assignments.ToArray(), null, null);
                else if (uri.AbsolutePath == "/v1.0/users")
                    page = new(Profiles.ToArray(), null, null);
                else
                {
                    var group = Guid.Parse(uri.AbsolutePath.Split('/')[3]);
                    page = new(Members[group], null, null);
                }
            }
            if (AfterRead is not null) await AfterRead();
            return page;
        }
    }

    private sealed class FakeConnections(GraphFixture graph) : IApplicationUserSyncConnectionResolver
    {
        public ComplianceMicrosoftResolvedConnection? Value { get; set; }
        public int InteractiveCalls { get; private set; }
        public int ScheduledCalls { get; private set; }
        public int Calls => InteractiveCalls + ScheduledCalls;
        public bool ChangeOnSecondResolution { get; set; }

        public Task<ComplianceMicrosoftResolvedConnection> ResolveAsync(
            Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
            CancellationToken cancellationToken)
        {
            InteractiveCalls++;
            return Task.FromResult(Current());
        }

        public Task<ComplianceMicrosoftResolvedConnection>
            ResolveForScheduledSynchronizationAsync(
                Guid targetOrganizationId,
                Guid connectionId,
                Guid connectionVersionId,
                CancellationToken cancellationToken)
        {
            ScheduledCalls++;
            return Task.FromResult(Current());
        }

        private ComplianceMicrosoftResolvedConnection Current()
        {
            var connection = Value ?? graph.Connection;

            return ChangeOnSecondResolution && Calls > 1
                ? connection with { ConnectionFingerprint = "changed" }
                : connection;
        }
    }

    private sealed class FixtureAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; } = new DefaultHttpContext();
    }

    private sealed class ServiceFixture : IAsyncDisposable
    {
        public GraphFixture Graph { get; } = new();
        public ArtyDbContext Db { get; }
        public Organization Organization { get; } = new() { Name = "Organization", Slug = "own" };
        public Organization Other { get; } = new() { Name = "Other", Slug = "other" };
        public User Actor { get; } = new() { Id = Guid.NewGuid().ToString(), DisplayName = "Admin" };
        public ArtyRole Role { get; } = new() { Name = "User administrator", Scope = "Organization" };
        public OrganizationIdentityProvider Provider { get; }
        public ApplicationUserDirectoryService Directory { get; }
        public ApplicationUserSyncPreviewService Service { get; }
        public FakeConnections Connections { get; }
        private readonly FixtureAccessor _accessor = new();
        public ApplicationUserDirectoryTarget Target => new("Organization", Organization.Id);
        public ApplicationUserSyncPreviewRequest Request => new(
            Provider.Id, Graph.ApplicationId, Graph.Connection.ConnectionId, Graph.Connection.ConnectionVersionId);

        private ServiceFixture()
        {
            Db = new(new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            Graph.Connection = Graph.Connection with { TargetOrganizationId = Organization.Id };
            Provider = new() {
                Organization = Organization, OrganizationId = Organization.Id,
                ProviderType = IdentityProviderType.MicrosoftEntra,
                ExternalTenantId = Graph.Connection.DirectoryTenantId.ToString("D"),
                Issuer = $"https://login.microsoftonline.com/{Graph.Connection.DirectoryTenantId:D}/v2.0"
            };
            Db.AddRange(Organization, Other, Actor, Role, Provider, new OrganizationMembership {
                User = Actor, UserId = Actor.Id, Organization = Organization,
                OrganizationId = Organization.Id, Role = Role, RoleId = Role.Id
            });
            AddPermission(Role, ArtyPermissions.Users.View);
            AddPermission(Role, ArtyPermissions.Users.Manage);
            SetContext(Organization.Id, AccessPath.DirectMember);
            Directory = new(Db, new HttpCurrentSecurityContext(_accessor, Db));
            Connections = new(Graph);
            Service = new(Db, Directory, Connections, new(Graph),
                NullLogger<ApplicationUserSyncPreviewService>.Instance);
        }

        public static async Task<ServiceFixture> Create()
        {
            var value = new ServiceFixture();
            await value.Db.SaveChangesAsync();
            Assert.NotNull(await value.Directory.RequireManagementAsync(value.Target));
            return value;
        }

        public void AddPermission(ArtyRole role, string name)
        {
            var permission = Db.Permissions.Local.SingleOrDefault(value => value.Name == name) ??
                new Permission { Name = name, Module = "test", Description = name };
            Db.RolePermissions.Add(new RolePermission {
                Role = role, RoleId = role.Id, Permission = permission, PermissionId = permission.Id
            });
        }

        public async Task<string> LinkIdentity(Guid objectId, Organization organization)
        {
            var user = new User { Id = Guid.NewGuid().ToString(),
                DisplayName = "Existing member", Email = "person@example.test" };
            var role = new ArtyRole { Name = "Existing role", Scope = "Organization" };
            Db.AddRange(user, role,
                new OrganizationMembership { User = user, UserId = user.Id,
                    Organization = organization, OrganizationId = organization.Id, Role = role, RoleId = role.Id },
                new UserExternalIdentity { User = user, UserId = user.Id,
                    ProviderType = IdentityProviderType.MicrosoftEntra, Issuer = Provider.Issuer,
                    Subject = "already-validated-subject", ExternalTenantId = Provider.ExternalTenantId,
                    ExternalObjectId = objectId.ToString("D") });
            await Db.SaveChangesAsync();
            return user.Id;
        }

        private void SetContext(Guid targetId, AccessPath path, Guid? grantId = null)
        {
            var claims = new List<Claim> {
                new(ClaimTypes.NameIdentifier, Actor.Id),
                new("targetOrganizationId", targetId.ToString()),
                new("accessPath", path.ToString())
            };
            if (grantId.HasValue) claims.Add(new("accessGrantId", grantId.Value.ToString()));
            _accessor.HttpContext!.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        }

        public void ClearInteractiveContext()
        {
            _accessor.HttpContext!.User =
                new ClaimsPrincipal(
                    new ClaimsIdentity());
        }
        public async Task DelegateActor(bool actorManage)
        {
            if (!actorManage)
                Db.RolePermissions.RemoveRange(Db.RolePermissions.Where(
                    value => value.RoleId == Role.Id && value.Permission.Name == ArtyPermissions.Users.Manage));
            var delegatedRole = new ArtyRole { Name = "Delegated user manager", Scope = "Organization" };
            AddPermission(delegatedRole, ArtyPermissions.Users.View);
            AddPermission(delegatedRole, ArtyPermissions.Users.Manage);
            var relationship = new OrganizationRelationship {
                SourceOrganization = Organization, SourceOrganizationId = Organization.Id,
                TargetOrganization = Other, TargetOrganizationId = Other.Id,
                RelationshipType = OrganizationRelationshipType.ProviderClient
            };
            var grant = new ThirdPartyAccessGrant {
                User = Actor, UserId = Actor.Id, TargetOrganization = Other, TargetOrganizationId = Other.Id,
                ActorOrganization = Organization, ActorOrganizationId = Organization.Id,
                OrganizationRelationship = relationship, OrganizationRelationshipId = relationship.Id,
                Role = delegatedRole, RoleId = delegatedRole.Id, AccessPath = AccessPath.ProviderDelegated
            };
            Db.AddRange(delegatedRole, relationship, grant);
            await Db.SaveChangesAsync();
            SetContext(Other.Id, AccessPath.ProviderDelegated, grant.Id);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
