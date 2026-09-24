using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceEntraCollectorsTests
{
    [Fact]
    public void Users_collector_declares_required_permissions()
    {
        var collector =
            UsersCollector(
                out _);

        Assert.Contains(
            "User.Read.All",
            collector.RequiredPermissions);

        Assert.Contains(
            "AuditLog.Read.All",
            collector.RequiredPermissions);

        Assert.Equal(
            ComplianceOperationsSyncScopes.Users,
            collector.ScopeKey);
    }

    [Fact]
    public async Task Users_collector_maps_profile_license_signin_and_service_signals()
    {
        var collector =
            UsersCollector(
                out var handler,
                """
                {
                  "value": [
                    {
                      "id": "user-1",
                      "signInActivity": {
                        "lastSignInDateTime": null,
                        "lastNonInteractiveSignInDateTime": "2026-09-14T12:00:00Z"
                      }
                    }
                  ]
                }
                """,
                """
                {
                  "value": [
                    {
                      "id": "user-1",
                      "displayName": "svc backup",
                      "userPrincipalName": "svc_backup@example.test",
                      "mail": "svc_backup@example.test",
                      "userType": "Member",
                      "accountEnabled": true,
                      "department": "IT",
                      "employeeType": "service",
                      "createdDateTime": "2026-01-01T00:00:00Z",
                      "assignedLicenses": [
                        {
                          "skuId": "11111111-1111-1111-1111-111111111111"
                        }
                      ]
                    }
                  ],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=u1"
                }
                """);

        var sink =
            new CapturingSink();

        var result =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var observation =
            Assert.Single(
                sink.Observations);

        Assert.Equal(
            ComplianceOperationsSourceObjectKinds.User,
            observation.ObjectKind);

        var payload =
            Deserialize<ComplianceUserObservationPayload>(
                observation.NormalizedPayloadJson);

        Assert.Equal(
            "svc backup",
            payload.DisplayName);

        Assert.Equal(
            "Enabled",
            payload.Status);

        Assert.True(
            payload.SignInActivityObserved);

        Assert.Single(
            payload.Licenses);

        Assert.DoesNotContain(
            "name-pattern",
            payload.ServiceAccountSignals);

        Assert.Contains(
            "sign-in-pattern",
            payload.ServiceAccountSignals);

        Assert.Contains(
            "source-type",
            payload.ServiceAccountSignals);

        Assert.Equal(
            "MicrosoftGraphUsersDeltaLinkV2",
            result.CursorKind);

        Assert.Equal(
            2,
            handler.Requests.Count);

        Assert.Contains(
            "$top=500",
            handler.Requests[0].Query,
            StringComparison.Ordinal);

        Assert.Contains(
            "signInActivity",
            handler.Requests[0].Query,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "signInActivity",
            handler.Requests[1].Query,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Users_collector_emits_deleted_user_tombstone()
    {
        var collector =
            UsersCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "deleted-user",
                      "@removed": {
                        "reason": "deleted"
                      }
                    }
                  ],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=u2"
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Delta));

        var observation =
            Assert.Single(
                sink.Observations);

        Assert.True(
            observation.IsDeleted);

        Assert.Equal(
            "{}",
            observation.NormalizedPayloadJson);
    }

    [Fact]
    public async Task Users_collector_follows_pagination_and_returns_terminal_delta()
    {
        var collector =
            UsersCollector(
                out var handler,
                EmptyCollection(),
                """
                {
                  "value": [],
                  "@odata.nextLink":
                    "https://graph.microsoft.com/v1.0/users/delta?$skiptoken=next"
                }
                """,
                """
                {
                  "value": [],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=final"
                }
                """);

        var result =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            3,
            handler.Requests.Count);

        Assert.Contains(
            "$deltatoken=final",
            result.CursorValue,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Users_delta_uses_persisted_delta_link()
    {
        var collector =
            UsersCollector(
                out var handler,
                """
                {
                  "value": [],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=new"
                }
                """);

        var previous =
            "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=old";

        _ =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Delta,
                    "MicrosoftGraphUsersDeltaLinkV2",
                    previous));

        Assert.Equal(
            previous,
            Assert.Single(
                handler.Requests)
                .AbsoluteUri);
    }

    [Fact]
    public async Task Users_delta_resets_legacy_signin_activity_cursor_without_rewriting_it()
    {
        var collector =
            UsersCollector(
                out var handler,
                EmptyDelta(
                    "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=users-v2"));

        var legacy =
            "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=legacy";

        var result =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Delta,
                    "MicrosoftGraphDeltaLink",
                    legacy));

        var request =
            Assert.Single(
                handler.Requests);

        Assert.NotEqual(
            legacy,
            request.AbsoluteUri);

        Assert.Contains(
            "/v1.0/users/delta?",
            request.AbsoluteUri,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "signInActivity",
            request.AbsoluteUri,
            StringComparison.Ordinal);

        Assert.Equal(
            "MicrosoftGraphUsersDeltaLinkV2",
            result.CursorKind);
    }

    [Fact]
    public async Task Users_collector_event_mode_requires_existing_delta_cursor()
    {
        var collector =
            UsersCollector(
                out _);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Event)));

        Assert.Equal(
            "compliance.entra.delta.missing",
            exception.Code);
    }

    [Fact]
    public void Groups_collector_declares_group_permissions()
    {
        var collector =
            GroupsCollector(
                out _);

        Assert.Contains(
            "Group.Read.All",
            collector.RequiredPermissions);

        Assert.Contains(
            "GroupMember.Read.All",
            collector.RequiredPermissions);

        Assert.Equal(
            ComplianceOperationsSyncScopes.Groups,
            collector.ScopeKey);
    }

    [Fact]
    public async Task Groups_collector_maps_group_membership_and_owner()
    {
        var collector =
            GroupsCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "group-1",
                      "displayName": "Admins",
                      "groupTypes": [],
                      "mail": "admins@example.test",
                      "mailEnabled": true,
                      "securityEnabled": true,
                      "isAssignableToRole": true,
                      "members@delta": [
                        {
                          "@odata.type": "#microsoft.graph.user",
                          "id": "user-1"
                        }
                      ],
                      "owners@delta": [
                        {
                          "@odata.type": "#microsoft.graph.user",
                          "id": "owner-1"
                        }
                      ]
                    }
                  ],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/groups/delta?$deltatoken=g1"
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            3,
            sink.Observations.Count);

        var group =
            sink.Observations[0];

        Assert.Equal(
            ComplianceOperationsSourceObjectKinds.Group,
            group.ObjectKind);

        Assert.Contains(
            sink.Observations,
            value =>
                value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .GroupMembership);

        Assert.Contains(
            sink.Observations,
            value =>
                value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .GroupOwner);
    }

    [Fact]
    public async Task Groups_collector_maps_nested_group_membership()
    {
        var collector =
            GroupsCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "parent",
                      "displayName": "Parent",
                      "groupTypes": [],
                      "securityEnabled": true,
                      "mailEnabled": false,
                      "members@delta": [
                        {
                          "@odata.type": "#microsoft.graph.group",
                          "id": "child"
                        }
                      ]
                    },
                    {
                      "id": "child",
                      "displayName": "Child",
                      "groupTypes": [],
                      "securityEnabled": true,
                      "mailEnabled": false
                    }
                  ],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/groups/delta?$deltatoken=g2"
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var relation =
            Assert.Single(
                sink.Observations,
                value =>
                    value.ObjectKind ==
                        ComplianceOperationsSourceObjectKinds
                            .GroupMembership);

        var payload =
            Deserialize<ComplianceGroupMembershipObservationPayload>(
                relation.NormalizedPayloadJson);

        Assert.Equal(
            ComplianceOperationsPrincipalKinds.Group,
            payload.MemberKind);

        Assert.Equal(
            "child",
            payload.MemberSourceObjectId);
    }

    [Fact]
    public async Task Groups_collector_maps_relationship_removals_to_tombstones()
    {
        var collector =
            GroupsCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "group-1",
                      "displayName": "Group 1",
                      "groupTypes": [],
                      "securityEnabled": true,
                      "mailEnabled": false,
                      "members@delta": [
                        {
                          "@odata.type": "#microsoft.graph.user",
                          "id": "user-1",
                          "@removed": {
                            "reason": "changed"
                          }
                        }
                      ],
                      "owners@delta": [
                        {
                          "@odata.type": "#microsoft.graph.user",
                          "id": "owner-1",
                          "@removed": {
                            "reason": "changed"
                          }
                        }
                      ]
                    }
                  ],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/groups/delta?$deltatoken=g3"
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Delta));

        var deleted =
            sink.Observations
                .Where(
                    value =>
                        value.IsDeleted)
                .ToArray();

        Assert.Equal(
            2,
            deleted.Length);
    }

    [Fact]
    public async Task Groups_collector_emits_group_tombstone()
    {
        var collector =
            GroupsCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "group-deleted",
                      "@removed": {
                        "reason": "deleted"
                      }
                    }
                  ],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/groups/delta?$deltatoken=g4"
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Delta));

        var observation =
            Assert.Single(
                sink.Observations);

        Assert.True(
            observation.IsDeleted);

        Assert.Equal(
            ComplianceOperationsSourceObjectKinds.Group,
            observation.ObjectKind);
    }

    [Fact]
    public async Task Groups_collector_returns_terminal_delta_cursor()
    {
        var collector =
            GroupsCollector(
                out var handler,
                """
                {
                  "value": [],
                  "@odata.nextLink":
                    "https://graph.microsoft.com/v1.0/groups/delta?$skiptoken=next"
                }
                """,
                """
                {
                  "value": [],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/groups/delta?$deltatoken=done"
                }
                """);

        var result =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            2,
            handler.Requests.Count);

        Assert.Contains(
            "$deltatoken=done",
            result.CursorValue,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Privileged_collector_declares_base_directory_role_permissions()
    {
        var collector =
            PrivilegedCollector(
                out _);

        Assert.Contains(
            "RoleManagement.Read.Directory",
            collector.RequiredPermissions);

        Assert.Contains(
            "GroupMember.Read.All",
            collector.RequiredPermissions);

        Assert.DoesNotContain(
            "RoleAssignmentSchedule.Read.Directory",
            collector.RequiredPermissions);

        Assert.DoesNotContain(
            "RoleEligibilitySchedule.Read.Directory",
            collector.RequiredPermissions);
    }

    [Fact]
    public async Task Privileged_collector_uses_base_assignments_when_PIM_permissions_are_not_configured()
    {
        var collector =
            PrivilegedCollector(
                out var handler,
                BaseGlobalAdminResponse());

        var result =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Full,
                    connection:
                        Connection(
                            approvedScopes:
                            [
                                "RoleManagement.Read.Directory",
                                "GroupMember.Read.All"
                            ])));

        Assert.False(
            result.SnapshotAuthoritative);

        Assert.Equal(
            "compliance.entra.pim.permissions_not_configured",
            result.CapabilityLimitationCode);

        var request =
            Assert.Single(
                handler.Requests);

        Assert.True(
            request.AbsolutePath.EndsWith(
                "/roleAssignments",
                StringComparison.Ordinal));
    }

    [Fact]
    public async Task Privileged_collector_falls_back_to_base_assignments_when_PIM_license_is_unavailable()
    {
        var collector =
            PrivilegedCollectorWithResponses(
                out var handler,
                new(
                    HttpStatusCode.OK,
                    BaseGlobalAdminResponse()),
                new(
                    HttpStatusCode.BadRequest,
                    """
                    {
                      "error": {
                        "code": "AadPremiumLicenseRequired",
                        "message": "Synthetic tenant licensing detail that must not escape."
                      }
                    }
                    """));

        var sink =
            new CapturingSink();

        var result =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        Assert.False(
            result.SnapshotAuthoritative);

        Assert.Equal(
            "compliance.entra.pim.license_required",
            result.CapabilityLimitationCode);

        var observation =
            Assert.Single(
                sink.Observations);

        var payload =
            Deserialize<CompliancePrivilegedAssignmentObservationPayload>(
                observation.NormalizedPayloadJson);

        Assert.False(
            payload.IsPimAssignment);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentStates.Active,
            payload.AssignmentState);

        Assert.Contains(
            ":base:",
            payload.SourceAssignmentId,
            StringComparison.Ordinal);

        Assert.Equal(
            2,
            handler.Requests.Count);

        Assert.True(
            handler.Requests[0]
                .AbsolutePath
                .EndsWith(
                    "/roleAssignments",
                    StringComparison.Ordinal));

        Assert.Contains(
            "/roleAssignmentScheduleInstances",
            handler.Requests[1]
                .AbsolutePath,
            StringComparison.Ordinal);
    }
    [Fact]
    public async Task Privileged_collector_does_not_hide_nonlicense_PIM_failure()
    {
        var collector =
            PrivilegedCollectorWithResponses(
                out var handler,
                new(
                    HttpStatusCode.OK,
                    EmptyCollection()),
                new(
                    HttpStatusCode.BadRequest,
                    """
                    {
                      "error": {
                        "code": "Request_UnsupportedQuery",
                        "message": "Synthetic remote detail."
                      }
                    }
                    """));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Full)));

        Assert.Equal(
            "compliance.microsoft.graph.request_failed",
            exception.Code);

        Assert.Equal(
            "Request_UnsupportedQuery",
            exception.RemoteCode);

        Assert.DoesNotContain(
            "Synthetic remote detail",
            exception.Message,
            StringComparison.Ordinal);

        Assert.Equal(
            2,
            handler.Requests.Count);

        Assert.True(
            handler.Requests[0]
                .AbsolutePath
                .EndsWith(
                    "/roleAssignments",
                    StringComparison.Ordinal));

        Assert.Contains(
            "/roleAssignmentScheduleInstances",
            handler.Requests[1]
                .AbsolutePath,
            StringComparison.Ordinal);
    }
    [Fact]
    public async Task Privileged_collector_maps_direct_global_administrator()
    {
        var collector =
            PrivilegedCollector(
                out _,
                // STEP240OBR33CR3GR1VR1_BASE_PREFLIGHT
                EmptyCollection(),
                ActiveGlobalAdminResponse(),
                EmptyCollection());

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var observation =
            Assert.Single(
                sink.Observations);

        var payload =
            Deserialize<CompliancePrivilegedAssignmentObservationPayload>(
                observation.NormalizedPayloadJson);

        Assert.Equal(
            "entra.global-administrator",
            payload.RoleStableKey);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentStates.Active,
            payload.AssignmentState);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentPaths.Direct,
            payload.AssignmentPath);
    }

    [Fact]
    public async Task Privileged_collector_maps_eligible_role()
    {
        var collector =
            PrivilegedCollector(
                out _,
                // STEP240OBR33CR3GR1VR1_BASE_PREFLIGHT
                EmptyCollection(),
                EmptyCollection(),
                """
                {
                  "value": [
                    {
                      "id": "eligible-1",
                      "principalId": "user-1",
                      "roleDefinitionId": "role-2",
                      "directoryScopeId": "/",
                      "startDateTime": "2026-01-01T00:00:00Z",
                      "endDateTime": "2027-01-01T00:00:00Z",
                      "principal": {
                        "@odata.type": "#microsoft.graph.user",
                        "id": "user-1"
                      },
                      "roleDefinition": {
                        "id": "role-2",
                        "templateId": "e8611ab8-c189-46e8-94e1-60213ab1f814",
                        "displayName": "Privileged Role Administrator"
                      }
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Manual));

        var payload =
            Deserialize<CompliancePrivilegedAssignmentObservationPayload>(
                Assert.Single(
                    sink.Observations)
                .NormalizedPayloadJson);

        Assert.Equal(
            "entra.privileged-role-administrator",
            payload.RoleStableKey);

        Assert.Equal(
            ComplianceOperationsPrivilegedAssignmentStates.Eligible,
            payload.AssignmentState);

        Assert.True(
            payload.IsPimAssignment);
    }

    [Fact]
    public async Task Privileged_group_assignment_expands_effective_users()
    {
        var collector =
            PrivilegedCollector(
                out _,
                // STEP240OBR33CR3GR1VR1_BASE_PREFLIGHT
                EmptyCollection(),
                """
                {
                  "value": [
                    {
                      "id": "active-group-1",
                      "principalId": "group-1",
                      "roleDefinitionId": "role-1",
                      "directoryScopeId": "/",
                      "assignmentType": "Assigned",
                      "principal": {
                        "@odata.type": "#microsoft.graph.group",
                        "id": "group-1"
                      },
                      "roleDefinition": {
                        "id": "role-1",
                        "templateId": "62e90394-69f5-4237-9190-012177145e10",
                        "displayName": "Global Administrator"
                      }
                    }
                  ]
                }
                """,
                """
                {
                  "value": [
                    { "id": "user-a" },
                    { "id": "user-b" }
                  ]
                }
                """,
                EmptyCollection());

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            2,
            sink.Observations.Count);

        Assert.All(
            sink.Observations,
            observation =>
            {
                var payload =
                    Deserialize<CompliancePrivilegedAssignmentObservationPayload>(
                        observation.NormalizedPayloadJson);

                Assert.Equal(
                    ComplianceOperationsPrivilegedAssignmentPaths.GroupBased,
                    payload.AssignmentPath);

                Assert.Equal(
                    "group-1",
                    payload.GroupSourceObjectId);
            });
    }

    [Fact]
    public async Task Privileged_custom_role_uses_deterministic_stable_key()
    {
        var collector =
            PrivilegedCollector(
                out _,
                // STEP240OBR33CR3GR1VR1_BASE_PREFLIGHT
                EmptyCollection(),
                """
                {
                  "value": [
                    {
                      "id": "active-custom",
                      "principalId": "user-1",
                      "roleDefinitionId": "AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE",
                      "directoryScopeId": "/",
                      "principal": {
                        "@odata.type": "#microsoft.graph.user",
                        "id": "user-1"
                      },
                      "roleDefinition": {
                        "id": "AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE",
                        "displayName": "Custom Role"
                      }
                    }
                  ]
                }
                """,
                EmptyCollection());

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var payload =
            Deserialize<CompliancePrivilegedAssignmentObservationPayload>(
                Assert.Single(
                    sink.Observations)
                .NormalizedPayloadJson);

        Assert.Equal(
            "entra.role.aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
            payload.RoleStableKey);
    }

    [Fact]
    public void Privileged_collector_declares_snapshot_reconciliation()
    {
        var collector =
            PrivilegedCollector(
                out _);

        var snapshot =
            Assert.IsAssignableFrom<
                IComplianceMicrosoftSnapshotReconciliationCollector>(
                    collector);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds.PrivilegedAssignment,
            snapshot.SnapshotObjectKinds);

        Assert.True(
            snapshot.ShouldReconcileSnapshot(
                ComplianceOperationsSyncModes.Full));

        Assert.True(
            snapshot.ShouldReconcileSnapshot(
                ComplianceOperationsSyncModes.Manual));

        Assert.False(
            snapshot.ShouldReconcileSnapshot(
                ComplianceOperationsSyncModes.Delta));
    }

    [Fact]
    public async Task Privileged_collector_rejects_delta_mode()
    {
        var collector =
            PrivilegedCollector(
                out _);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Delta)));

        Assert.Equal(
            "compliance.entra.privileged.snapshot_mode_required",
            exception.Code);
    }

    [Fact]
    public async Task Entra_collectors_honor_GCC_High_graph_root()
    {
        var collector =
            UsersCollector(
                out var handler,
                EmptyCollection(),
                EmptyDelta(
                    "https://graph.microsoft.us/v1.0/users/delta?$deltatoken=high"));

        _ =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Full,
                    connection:
                        Connection(
                            "https://graph.microsoft.us",
                            "https://login.microsoftonline.us",
                            "GCCHigh")));

        Assert.Equal(
            2,
            handler.Requests.Count);

        Assert.All(
            handler.Requests,
            request =>
                Assert.Equal(
                    "graph.microsoft.us",
                    request.Host));
    }

    [Fact]
    public void Program_registers_Entra_collectors_and_coordinator()
    {
        var source =
            Regex.Replace(
                File.ReadAllText(
                    Path.Combine(
                        FindRepositoryRoot(),
                        "apps",
                        "arty-api",
                        "Program.cs")),
                @"\s+",
                string.Empty);

        Assert.Contains(
            "ComplianceEntraUsersCollector",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceEntraGroupsCollector",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceEntraPrivilegedAccessCollector",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceEntraInventorySyncCoordinatorTenantService",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Users_collector_enriches_license_metadata_when_permission_is_approved()
    {
        var skuId =
            Guid.Parse(
                "11111111-1111-1111-1111-111111111111");

        var collector =
            UsersCollector(
                out var handler,
                EmptyCollection(),
                $$"""
                {
                  "value": [
                    {
                      "id": "tenant-sku-1",
                      "skuId": "{{skuId:D}}",
                      "skuPartNumber": "M365_BUSINESS_PREMIUM"
                    }
                  ]
                }
                """,
                $$"""
                {
                  "value": [
                    {
                      "id": "user-license-friendly",
                      "displayName": "License Friendly User",
                      "userPrincipalName": "license-friendly@example.test",
                      "userType": "Member",
                      "accountEnabled": true,
                      "assignedLicenses": [
                        {
                          "skuId": "{{skuId:D}}"
                        }
                      ]
                    }
                  ],
                  "@odata.deltaLink":
                    "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=license-friendly"
                }
                """);

        var sink =
            new CapturingSink();

        var result =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full,
                    connection:
                        Connection(
                            approvedScopes:
                            [
                                "User.Read.All",
                                "AuditLog.Read.All",
                                "LicenseAssignment.Read.All"
                            ])));

        var observation =
            Assert.Single(
                sink.Observations);

        var payload =
            Deserialize<ComplianceUserObservationPayload>(
                observation.NormalizedPayloadJson);

        var license =
            Assert.Single(
                payload.Licenses);

        Assert.Equal(
            "M365_BUSINESS_PREMIUM",
            license.SkuPartNumber);

        Assert.Equal(
            "M365_BUSINESS_PREMIUM",
            license.DisplayName);

        Assert.Null(
            result.CapabilityLimitationCode);

        Assert.Contains(
            handler.Requests,
            request =>
                request.AbsolutePath.EndsWith(
                    "/subscribedSkus",
                    StringComparison.Ordinal));
    }

    [Fact]
    public async Task Users_collector_reports_license_metadata_limitation_without_broadening_permissions()
    {
        var collector =
            UsersCollector(
                out var handler,
                EmptyCollection(),
                EmptyDelta(
                    "https://graph.microsoft.com/v1.0/users/delta?$deltatoken=no-license-metadata"));

        var result =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            "compliance.entra.licenses.metadata_permission_not_configured",
            result.CapabilityLimitationCode);

        Assert.DoesNotContain(
            handler.Requests,
            request =>
                request.AbsolutePath.EndsWith(
                    "/subscribedSkus",
                    StringComparison.Ordinal));
    }
    private static ComplianceEntraUsersCollector
        UsersCollector(
            out QueueHandler handler,
            params string[] responses)
    {
        var graph =
            Graph(
                out handler,
                responses);

        return new(
            graph);
    }

    private static ComplianceEntraGroupsCollector
        GroupsCollector(
            out QueueHandler handler,
            params string[] responses)
    {
        var graph =
            Graph(
                out handler,
                responses);

        return new(
            graph);
    }

    private static ComplianceEntraPrivilegedAccessCollector
        PrivilegedCollector(
            out QueueHandler handler,
            params string[] responses)
    {
        var graph =
            Graph(
                out handler,
                responses);

        return new(
            graph);
    }

    private static ComplianceEntraPrivilegedAccessCollector
        PrivilegedCollectorWithResponses(
            out QueueHandler handler,
            params SyntheticGraphResponse[] responses)
    {
        handler =
            new QueueHandler(
                responses);

        var graph =
            new ComplianceMicrosoftGraphClient(
                new FakeHttpClientFactory(
                    handler),
                new FakeTokenProvider());

        return new(
            graph);
    }

    private static ComplianceMicrosoftGraphClient Graph(
        out QueueHandler handler,
        params string[] responses)
    {
        handler =
            new QueueHandler(
                responses.Length == 0
                    ? new[]
                    {
                        EmptyCollection()
                    }
                    : responses);

        return new(
            new FakeHttpClientFactory(
                handler),
            new FakeTokenProvider());
    }

    private static ComplianceMicrosoftCollectorContext
        Context(
            IComplianceMicrosoftObservationSink sink,
            string mode,
            string? cursorKind = null,
            string? cursorValue = null,
            ComplianceMicrosoftResolvedConnection? connection = null)
    {
        var resolved =
            connection ??
            Connection();

        return new(
            resolved,
            new ComplianceMicrosoftExecutionContext(
                resolved.TargetOrganizationId,
                null,
                null,
                null,
                null,
                null),
            mode,
            cursorKind,
            cursorValue,
            Guid.NewGuid(),
            sink);
    }

    private static ComplianceMicrosoftResolvedConnection
        Connection(
            string graphRoot =
                "https://graph.microsoft.com",
            string authorityRoot =
                "https://login.microsoftonline.com",
            string cloud =
                "Commercial",
            IReadOnlyList<string>? approvedScopes =
                null)
    {
        return new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            cloud,
            "ApplicationOAuth",
            new string(
                'a',
                64),
            new Uri(
                graphRoot),
            new Uri(
                authorityRoot),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "secretref:test",
            [
                new Uri(
                    graphRoot).Host,
                new Uri(
                    authorityRoot).Host
            ],
            approvedScopes ??
            [
                "User.Read.All",
                "AuditLog.Read.All",
                "Group.Read.All",
                "GroupMember.Read.All",
                "RoleAssignmentSchedule.Read.Directory",
                "RoleEligibilitySchedule.Read.Directory",
                "RoleManagement.Read.Directory"
            ]);
    }

    private static T Deserialize<T>(
        string json)
    {
        return JsonSerializer.Deserialize<T>(
                   json,
                   new JsonSerializerOptions
                   {
                       PropertyNameCaseInsensitive =
                           true
                   }) ??
               throw new InvalidOperationException(
                   "Payload deserialization failed.");
    }

    private static string EmptyCollection() =>
        """{"value":[]}""";

    private static string EmptyDelta(
        string deltaLink) =>
        $$"""
        {
          "value": [],
          "@odata.deltaLink": "{{deltaLink}}"
        }
        """;

    private static string BaseGlobalAdminResponse() =>
        """
        {
          "value": [
            {
              "id": "base-global-admin",
              "principalId": "user-1",
              "roleDefinitionId": "role-global-admin",
              "directoryScopeId": "/",
              "principal": {
                "@odata.type": "#microsoft.graph.user",
                "id": "user-1"
              },
              "roleDefinition": {
                "id": "role-global-admin",
                "templateId": "62e90394-69f5-4237-9190-012177145e10",
                "displayName": "Global Administrator"
              }
            }
          ]
        }
        """;

    private static string ActiveGlobalAdminResponse() =>
        """
        {
          "value": [
            {
              "id": "active-global-admin",
              "principalId": "user-1",
              "roleDefinitionId": "role-global-admin",
              "directoryScopeId": "/",
              "startDateTime": "2026-01-01T00:00:00Z",
              "assignmentType": "Assigned",
              "roleAssignmentOriginId": "origin-1",
              "roleAssignmentScheduleId": "origin-1",
              "principal": {
                "@odata.type": "#microsoft.graph.user",
                "id": "user-1"
              },
              "roleDefinition": {
                "id": "role-global-admin",
                "templateId": "62e90394-69f5-4237-9190-012177145e10",
                "displayName": "Global Administrator"
              }
            }
          ]
        }
        """;

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }

    private sealed class CapturingSink
        : IComplianceMicrosoftObservationSink
    {
        public List<ComplianceMicrosoftObservationEnvelope>
            Observations { get; } =
                [];

        public Task AcceptAsync(
            ComplianceMicrosoftObservationEnvelope observation,
            CancellationToken cancellationToken = default)
        {
            Observations.Add(
                observation);

            return Task.CompletedTask;
        }
    }

    private sealed class FakeTokenProvider
        : IComplianceMicrosoftAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(
            ComplianceMicrosoftTokenRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                "synthetic-token");
    }

    private sealed class FakeHttpClientFactory
        : IHttpClientFactory
    {
        private readonly HttpMessageHandler
            _handler;

        public FakeHttpClientFactory(
            HttpMessageHandler handler)
        {
            _handler =
                handler;
        }

        public HttpClient CreateClient(
            string name) =>
            new(
                _handler,
                disposeHandler:
                    false);
    }

    private sealed record SyntheticGraphResponse(
        HttpStatusCode StatusCode,
        string Body);

    private sealed class QueueHandler
        : HttpMessageHandler
    {
        private readonly Queue<SyntheticGraphResponse>
            _responses;

        public QueueHandler(
            IEnumerable<string> responses)
            : this(
                responses.Select(
                    value =>
                        new SyntheticGraphResponse(
                            HttpStatusCode.OK,
                            value)))
        {
        }

        public QueueHandler(
            IEnumerable<SyntheticGraphResponse> responses)
        {
            _responses =
                new Queue<SyntheticGraphResponse>(
                    responses);
        }

        public List<Uri> Requests { get; } =
            [];

        protected override Task<HttpResponseMessage>
            SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
        {
            Requests.Add(
                request.RequestUri ??
                throw new InvalidOperationException(
                    "Request URI was missing."));

            if (_responses.Count == 0)
            {
                throw new InvalidOperationException(
                    "No synthetic Graph response remains.");
            }

            var response =
                _responses.Dequeue();

            return Task.FromResult(
                new HttpResponseMessage(
                    response.StatusCode)
                {
                    Content =
                        new StringContent(
                            response.Body,
                            System.Text.Encoding.UTF8,
                            "application/json")
                });
        }
    }
}
