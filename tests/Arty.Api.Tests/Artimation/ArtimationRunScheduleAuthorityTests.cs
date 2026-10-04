using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Xunit;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunScheduleAuthorityTests
{
    private static readonly Guid Target = Guid.NewGuid();
    private static readonly Guid Assessment = Guid.NewGuid();
    private static ActiveSecurityContext Current() => new(Guid.NewGuid(), Target, Target, null, AccessPath.DirectMember, null, null,
        new HashSet<string>([P.Automation.View, P.Schedule.Manage, P.Schedule.Pause, P.Schedule.Resume, P.Collection.Collect,
            P.Connection.View, P.Script.View, P.Script.Execute, ArtyPermissions.Artifact.View, ArtyPermissions.Assessment.View], StringComparer.Ordinal));
    [Theory]
    [InlineData(P.Schedule.Manage)]
    [InlineData(P.Collection.Collect)]
    [InlineData(P.Automation.View)]
    [InlineData(P.Connection.View)]
    [InlineData(ArtyPermissions.Artifact.View)]
    [InlineData(ArtyPermissions.Assessment.View)]
    [InlineData(P.Script.Execute)]
    [InlineData(P.Script.View)]
    public void ActivationNeedsEveryIndependentPermissionAndScriptDependency(string permission)
    {
        var current = Current(); var permissions = new HashSet<string>(current.Permissions); permissions.Remove(permission);
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationRunScheduleAuthority.Require(current with { Permissions = permissions }, Target, Assessment, "Create", true));
    }
    [Theory]
    [InlineData("Pause", P.Schedule.Pause)]
    [InlineData("Retire", P.Schedule.Manage)]
    public void StoppingFutureWorkDoesNotRequireCollectionPermission(string operation, string permission)
    {
        var current = Current() with { Permissions = new HashSet<string>([P.Automation.View, permission], StringComparer.Ordinal) };
        var actor = ArtimationRunScheduleAuthority.Require(current, Target, null, operation);
        Assert.Equal(Target, actor.TargetOrganizationId);
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationRunScheduleAuthority.Require(current, Target, null, "Resume"));
    }
    [Theory]
    [InlineData("foreign-target")]
    [InlineData("empty-user")]
    [InlineData("empty-actor")]
    [InlineData("direct-grant")]
    [InlineData("delegated-no-grant")]
    [InlineData("delegated-empty-grant")]
    [InlineData("external")]
    [InlineData("wrong-assessment")]
    [InlineData("wildcard")]
    public void CallerContextCannotGrantTargetOrScheduleAuthority(string invalid)
    {
        var current = Current();
        current = invalid switch
        {
            "foreign-target" => current with { TargetOrganizationId = Guid.NewGuid() },
            "empty-user" => current with { UserId = Guid.Empty },
            "empty-actor" => current with { ActorOrganizationId = Guid.Empty },
            "direct-grant" => current with { AccessGrantId = Guid.NewGuid() },
            "delegated-no-grant" => current with { AccessPath = AccessPath.ProviderDelegated, ActorOrganizationId = Guid.NewGuid(), AccessGrantId = null },
            "delegated-empty-grant" => current with { AccessPath = AccessPath.ProviderDelegated, ActorOrganizationId = Guid.NewGuid(), AccessGrantId = Guid.Empty },
            "external" => current with { AccessPath = AccessPath.ExternalGrant },
            "wrong-assessment" => current with { AssessmentId = Guid.NewGuid() },
            _ => current with { Permissions = new HashSet<string>(["*"], StringComparer.Ordinal) }
        };
        Assert.Throws<UnauthorizedAccessException>(() => ArtimationRunScheduleAuthority.Require(current, Target, Assessment, "Create"));
    }
    [Fact]
    public void ProviderActorAndExactGrantRemainDistinctFromTarget()
    {
        var current = Current() with { ActorOrganizationId = Guid.NewGuid(), AccessPath = AccessPath.ProviderDelegated,
            AccessGrantId = Guid.NewGuid(), Designation = AccessDesignation.Consultant };
        var actor = ArtimationRunScheduleAuthority.Require(current, Target, Assessment, "Create");
        Assert.Equal(current.ActorOrganizationId, actor.ActorOrganizationId); Assert.Equal(Target, actor.TargetOrganizationId);
        Assert.Equal(current.AccessGrantId, actor.AccessGrantId); Assert.Equal("Consultant", actor.Designation);
    }
    [Theory]
    [InlineData("root", "actorOrganizationId")]
    [InlineData("root", "permissions")]
    [InlineData("draft", "sourceOwnerOrganizationId")]
    [InlineData("selection", "connectionDescriptor")]
    [InlineData("selection", "credentialReference")]
    [InlineData("limits", "targetOrganizationId")]
    [InlineData("limits", "clientSecret")]
    [InlineData("recurrence", "accessGrantId")]
    public void RootAndEveryNestedDtoRejectCallerAuthorityOrCredentials(string location, string field)
    {
        var json = JsonSerializer.SerializeToNode(Request(), new JsonSerializerOptions(JsonSerializerDefaults.Web))!.AsObject();
        var draft = json["draft"]!.AsObject(); var selection = draft["selection"]!.AsObject();
        var destination = location switch { "root" => json, "draft" => draft, "selection" => selection,
            "limits" => selection["schedulingLimits"]!.AsObject(), _ => draft["recurrence"]!.AsObject() };
        destination[field] = "caller-authority-sentinel";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationRunScheduleEndpoints.CreateScheduleRequest>(json.ToJsonString(), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
    [Fact]
    public void DeclaredVariableDataIsNotMistakenForExecutionAuthority()
    {
        var request = Request(); request = request with { Draft = request.Draft with { Selection = request.Draft.Selection with
            { InitialVariablesJson = "{\"tenantId\":\"governed-data-only\"}" } } };
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var restored = JsonSerializer.Deserialize<ArtimationRunScheduleEndpoints.CreateScheduleRequest>(JsonSerializer.Serialize(request, options), options)!;
        Assert.Equal(request.Draft.Selection.InitialVariablesJson, restored.Draft.Selection.InitialVariablesJson);
    }
    private static ArtimationRunScheduleEndpoints.CreateScheduleRequest Request() => new("daily-evidence", new("Daily evidence",
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), SchedulingLimits: new()),
        new(new DateTime(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc), "UTC", "FREQ=DAILY")));
}