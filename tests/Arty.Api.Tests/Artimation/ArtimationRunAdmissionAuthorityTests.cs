using System.Text.Json;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunAdmissionAuthorityTests
{
    private static readonly string[] BaselinePermissions =
    {
        P.Collection.Collect, P.Automation.View, P.Connection.View, ArtyPermissions.Artifact.View
    };

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Direct_member_with_collection_and_read_permissions_preserves_canonical_actor()
    {
        var current = Context();
        var actor = ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, null);
        Assert.Equal(current.UserId, actor.UserId);
        Assert.Equal(current.TargetOrganizationId, actor.ActorOrganizationId);
        Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
        Assert.Equal(AccessPath.DirectMember.ToString(), actor.AccessPath);
        Assert.Null(actor.AccessGrantId);
    }

    [Fact]
    public void Provider_collection_preserves_distinct_actor_target_and_exact_grant_and_designation()
    {
        var current = Context() with
        {
            ActorOrganizationId = Guid.NewGuid(), AccessPath = AccessPath.ProviderDelegated,
            AccessGrantId = Guid.NewGuid(), Designation = AccessDesignation.Consultant
        };
        var actor = ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, null);
        Assert.Equal(current.UserId, actor.UserId);
        Assert.Equal(current.ActorOrganizationId, actor.ActorOrganizationId);
        Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
        Assert.NotEqual(actor.ActorOrganizationId, actor.TargetOrganizationId);
        Assert.Equal(current.AccessGrantId, actor.AccessGrantId);
        Assert.Equal(AccessPath.ProviderDelegated.ToString(), actor.AccessPath);
        Assert.Equal(AccessDesignation.Consultant.ToString(), actor.Designation);
    }

    [Fact]
    public void Organization_scope_may_select_a_target_assessment_with_assessment_view()
    {
        var current = WithPermissions(Context(), BaselinePermissions.Append(ArtyPermissions.Assessment.View));
        var actor = ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, Guid.NewGuid());
        Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
        Assert.Equal(current.UserId, actor.UserId);
    }

    [Fact]
    public void Assessment_scope_admits_only_the_same_selected_assessment()
    {
        var assessment = Guid.NewGuid();
        var current = WithPermissions(Context(), BaselinePermissions.Append(ArtyPermissions.Assessment.View))
            with { AssessmentId = assessment };
        var actor = ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, assessment);
        Assert.Equal(current.ActorOrganizationId, actor.ActorOrganizationId);
        Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
    }

    [Fact]
    public void Missing_canonical_context_cannot_authorize_admission()
    {
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.Require(null, Guid.NewGuid(), null));
    }

    [Theory]
    [InlineData("wrong-target")]
    [InlineData("empty-active-target")]
    [InlineData("empty-user")]
    [InlineData("missing-actor")]
    [InlineData("empty-actor")]
    [InlineData("direct-foreign-actor")]
    [InlineData("direct-grant")]
    [InlineData("direct-empty-grant")]
    [InlineData("provider-no-grant")]
    [InlineData("provider-empty-grant")]
    [InlineData("provider-same-actor")]
    [InlineData("external-assessor")]
    [InlineData("external-consultant")]
    [InlineData("external-reviewer")]
    [InlineData("unknown-access-path")]
    [InlineData("scoped-assessment-other")]
    [InlineData("scoped-assessment-omitted")]
    [InlineData("empty-current-assessment")]
    [InlineData("empty-selected-assessment")]
    [InlineData("empty-requested-target")]
    public void Unsafe_identity_access_path_or_assessment_context_is_denied(string mutation)
    {
        var current = WithPermissions(Context(), BaselinePermissions.Append(ArtyPermissions.Assessment.View));
        var target = current.TargetOrganizationId;
        Guid? assessment = null;
        switch (mutation)
        {
            case "wrong-target": current = current with { TargetOrganizationId = Guid.NewGuid() }; break;
            case "empty-active-target": current = current with { TargetOrganizationId = Guid.Empty }; break;
            case "empty-user": current = current with { UserId = Guid.Empty }; break;
            case "missing-actor": current = current with { ActorOrganizationId = null }; break;
            case "empty-actor": current = current with { ActorOrganizationId = Guid.Empty }; break;
            case "direct-foreign-actor": current = current with { ActorOrganizationId = Guid.NewGuid() }; break;
            case "direct-grant": current = current with { AccessGrantId = Guid.NewGuid() }; break;
            case "direct-empty-grant": current = current with { AccessGrantId = Guid.Empty }; break;
            case "provider-no-grant": current = current with
                { AccessPath = AccessPath.ProviderDelegated, ActorOrganizationId = Guid.NewGuid(), AccessGrantId = null }; break;
            case "provider-empty-grant": current = current with
                { AccessPath = AccessPath.ProviderDelegated, ActorOrganizationId = Guid.NewGuid(), AccessGrantId = Guid.Empty }; break;
            case "provider-same-actor": current = current with
                { AccessPath = AccessPath.ProviderDelegated, AccessGrantId = Guid.NewGuid() }; break;
            case "external-assessor": current = External(current, AccessDesignation.Assessor); break;
            case "external-consultant": current = External(current, AccessDesignation.Consultant); break;
            case "external-reviewer": current = External(current, AccessDesignation.Reviewer); break;
            case "unknown-access-path": current = current with { AccessPath = (AccessPath)99 }; break;
            case "scoped-assessment-other":
                current = current with { AssessmentId = Guid.NewGuid() }; assessment = Guid.NewGuid(); break;
            case "scoped-assessment-omitted": current = current with { AssessmentId = Guid.NewGuid() }; break;
            case "empty-current-assessment": current = current with { AssessmentId = Guid.Empty }; assessment = Guid.NewGuid(); break;
            case "empty-selected-assessment": assessment = Guid.Empty; break;
            case "empty-requested-target": target = Guid.Empty; break;
            default: throw new InvalidOperationException("Unknown authority mutation.");
        }
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.Require(current, target, assessment));
    }

    [Theory]
    [InlineData(P.Collection.Collect)]
    [InlineData(P.Automation.View)]
    [InlineData(P.Connection.View)]
    [InlineData(ArtyPermissions.Artifact.View)]
    public void Every_collection_or_read_permission_is_independently_required(string missing)
    {
        var permissions = BaselinePermissions.Where(value => value != missing).Concat(new[]
        {
            P.View, P.Manage, P.Execute, P.Runner.Admin,
            P.Connection.Publish, P.Connection.Activate, P.Script.View, P.Script.Execute
        });
        var current = WithPermissions(Context(), permissions);
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, null));
    }

    [Theory]
    [InlineData("legacy")]
    [InlineData("wildcards")]
    [InlineData("case-substitution")]
    [InlineData("other-sensitive-actions")]
    public void Broad_legacy_or_other_action_permissions_do_not_authorize_manual_collection(string mode)
    {
        var permissions = mode switch
        {
            "legacy" => new[] { P.View, P.Manage, P.Execute },
            "wildcards" => new[] { "*", "artimation.*", "artimation.collection.*", "artifact.*" },
            "case-substitution" => BaselinePermissions.Select(value => value.ToUpperInvariant()).ToArray(),
            "other-sensitive-actions" => new[] { P.Connection.View, P.Connection.Publish, P.Connection.Activate,
                P.Script.View, P.Script.Execute, P.Runner.Admin, ArtyPermissions.Artifact.Upload, ArtyPermissions.Assessment.Manage },
            _ => throw new InvalidOperationException()
        };
        var current = WithPermissions(Context(), permissions);
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, null));
    }

    [Fact]
    public void Selecting_an_assessment_requires_its_own_view_permission()
    {
        var current = Context();
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, Guid.NewGuid()));
    }

    [Fact]
    public void Script_execute_is_conditional_on_the_verified_plan()
    {
        var current = Context();
        _ = ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, null, requiresScript: false);
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, null, requiresScript: true));
    }

    [Theory]
    [InlineData(P.Script.View)]
    [InlineData(P.Script.Execute)]
    public void Script_admission_requires_both_execute_and_its_view_prerequisite(string missing)
    {
        var permissions = BaselinePermissions.Concat(new[] { P.Script.View, P.Script.Execute }).Where(value => value != missing);
        var current = WithPermissions(Context(), permissions);
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, null, requiresScript: true));
    }

    [Fact]
    public void Governed_script_consumption_does_not_require_script_or_recipe_publication_permissions()
    {
        var current = WithPermissions(Context(), BaselinePermissions.Concat(new[] { P.Script.View, P.Script.Execute }));
        var actor = ArtimationRunAdmissionAuthority.Require(current, current.TargetOrganizationId, null, requiresScript: true);
        Assert.Equal(current.UserId, actor.UserId);
        Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
    }

    [Theory]
    [InlineData("recipe")]
    [InlineData("recipeDescriptor")]
    [InlineData("recipeOwnerOrganizationId")]
    [InlineData("actorOrganizationId")]
    [InlineData("targetOrganizationId")]
    [InlineData("accessGrantId")]
    [InlineData("credentialReference")]
    [InlineData("clientSecret")]
    [InlineData("metadataJson")]
    [InlineData("fingerprint")]
    [InlineData("executionId")]
    [InlineData("correlationId")]
    [InlineData("runnerInstanceId")]
    [InlineData("targetMachineId")]
    [InlineData("plan")]
    [InlineData("sourceConnectionId")]
    [InlineData("sourceId")]
    [InlineData("authority")]
    [InlineData("approvedHosts")]
    [InlineData("CrEdEnTiAlReFeReNcE")]
    public void Public_manual_request_rejects_caller_authority_descriptors_or_credentials(string field)
    {
        var document = ValidRequest();
        document[field] = new { organizationId = Guid.NewGuid(), value = "synthetic-untrusted-authority" };
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationJobEndpoints.ManualRunRequest>(
            JsonSerializer.Serialize(document, WebJson), WebJson));
    }

    [Theory]
    [InlineData("credentialReference")]
    [InlineData("clientSecret")]
    [InlineData("source")]
    [InlineData("sourceId")]
    [InlineData("tenantId")]
    [InlineData("clientId")]
    [InlineData("targetOrganizationId")]
    [InlineData("actorOrganizationId")]
    [InlineData("authenticationMode")]
    [InlineData("metadataJson")]
    [InlineData("permissions")]
    [InlineData("approvedScopes")]
    public void Nested_public_scheduling_limits_reject_unknown_authority_or_secret_fields(string field)
    {
        var document = ValidRequest();
        document["schedulingLimits"] = new Dictionary<string, object>
        {
            ["maximumConcurrency"] = 4,
            [field] = new { reference = "synthetic-untrusted-secret-reference" }
        };
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationJobEndpoints.ManualRunRequest>(
            JsonSerializer.Serialize(document, WebJson), WebJson));
    }

    [Fact]
    public void Minimal_public_request_contains_only_selection_and_idempotency_inputs()
    {
        var document = ValidRequest();
        var request = JsonSerializer.Deserialize<ArtimationJobEndpoints.ManualRunRequest>(
            JsonSerializer.Serialize(document, WebJson), WebJson)!;
        Assert.Equal((Guid)document["artifactDefinitionId"], request.ArtifactDefinitionId);
        Assert.Equal((Guid)document["artifactDefinitionVersionId"], request.ArtifactDefinitionVersionId);
        Assert.Equal((Guid)document["connectionId"], request.ConnectionId);
        Assert.Equal((Guid)document["connectionVersionId"], request.ConnectionVersionId);
        Assert.Equal("manual-admission-authority-test", request.IdempotencyKey);
        Assert.Null(request.AssessmentId);
        Assert.Equal("{}", request.InitialVariablesJson);
        Assert.Null(request.SchedulingLimits);
    }

    [Fact]
    public void Public_scheduling_limits_preserve_known_bounded_inputs_when_mapped_to_runtime_contract()
    {
        var document = ValidRequest();
        document["maxAttempts"] = 3;
        document["retryBaseDelaySeconds"] = 20;
        document["timeoutSeconds"] = 120;
        document["initialVariablesJson"] = "{\"includeDisabled\":false}";
        document["schedulingLimits"] = new
        {
            maximumInvocations = 24, maximumNodeVisits = 96, maximumConcurrency = 4,
            maximumExecutionSeconds = 120, maximumPayloadBytes = 4096
        };
        var request = JsonSerializer.Deserialize<ArtimationJobEndpoints.ManualRunRequest>(
            JsonSerializer.Serialize(document, WebJson), WebJson)!;
        Assert.Equal(3, request.MaxAttempts);
        Assert.Equal(20, request.RetryBaseDelaySeconds);
        Assert.Equal(120, request.TimeoutSeconds);
        Assert.Equal("{\"includeDisabled\":false}", request.InitialVariablesJson);
        var limits = Assert.IsType<ArtimationJobEndpoints.ManualRunLimitsRequest>(request.SchedulingLimits).ToLimits();
        Assert.Equal(24, limits.MaximumInvocations);
        Assert.Equal(96, limits.MaximumNodeVisits);
        Assert.Equal(4, limits.MaximumConcurrency);
        Assert.Equal(120, limits.MaximumExecutionSeconds);
        Assert.Equal(4096, limits.MaximumPayloadBytes);
    }

    private static Dictionary<string, object> ValidRequest() => new()
    {
        ["artifactDefinitionId"] = Guid.NewGuid(), ["artifactDefinitionVersionId"] = Guid.NewGuid(),
        ["connectionId"] = Guid.NewGuid(), ["connectionVersionId"] = Guid.NewGuid(),
        ["idempotencyKey"] = "manual-admission-authority-test"
    };

    private static ActiveSecurityContext Context()
    {
        var target = Guid.NewGuid();
        return new(Guid.NewGuid(), target, target, null, AccessPath.DirectMember, null, null,
            new HashSet<string>(BaselinePermissions, StringComparer.Ordinal));
    }

    private static ActiveSecurityContext WithPermissions(ActiveSecurityContext current, IEnumerable<string> permissions) =>
        current with { Permissions = new HashSet<string>(permissions, StringComparer.Ordinal) };

    private static ActiveSecurityContext External(ActiveSecurityContext current, AccessDesignation designation) =>
        current with { ActorOrganizationId = Guid.NewGuid(), AccessPath = AccessPath.ExternalGrant,
            AccessGrantId = Guid.NewGuid(), Designation = designation };
}