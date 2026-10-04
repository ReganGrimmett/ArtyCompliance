using System.Text.Json;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunContinuationAuthorityTests
{
    private static readonly string[] BasePermissions =
    [
        P.Collection.Collect, P.Automation.View, P.Connection.View, ArtyPermissions.Artifact.View, P.Runs.View
    ];
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public void Authorized_direct_continuation_derives_the_current_human_actor(string operation)
    {
        var current = Context(operation);
        var actor = ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation);
        Assert.Equal(current.UserId, actor.UserId); Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
        Assert.Equal(current.TargetOrganizationId, actor.ActorOrganizationId);
        Assert.Equal(AccessPath.DirectMember.ToString(), actor.AccessPath); Assert.Null(actor.AccessGrantId);
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public void Delegated_continuation_preserves_the_exact_current_provider_grant_and_target(string operation)
    {
        var current = Context(operation) with
        {
            AccessPath = AccessPath.ProviderDelegated, ActorOrganizationId = Guid.NewGuid(),
            AccessGrantId = Guid.NewGuid(), Designation = AccessDesignation.Consultant
        };
        var actor = ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation);
        Assert.Equal(current.UserId, actor.UserId); Assert.Equal(current.ActorOrganizationId, actor.ActorOrganizationId);
        Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
        Assert.NotEqual(actor.ActorOrganizationId, actor.TargetOrganizationId);
        Assert.Equal(current.AccessGrantId, actor.AccessGrantId);
        Assert.Equal(AccessDesignation.Consultant.ToString(), actor.Designation);
        Assert.Equal(AccessPath.ProviderDelegated.ToString(), actor.AccessPath);
    }

    [Theory]
    [InlineData("Retry", P.Collection.Collect)]
    [InlineData("Retry", P.Automation.View)]
    [InlineData("Retry", P.Connection.View)]
    [InlineData("Retry", ArtyPermissions.Artifact.View)]
    [InlineData("Retry", P.Runs.View)]
    [InlineData("Retry", P.Runs.Retry)]
    [InlineData("Rerun", P.Collection.Collect)]
    [InlineData("Rerun", P.Automation.View)]
    [InlineData("Rerun", P.Connection.View)]
    [InlineData("Rerun", ArtyPermissions.Artifact.View)]
    [InlineData("Rerun", P.Runs.View)]
    [InlineData("Rerun", P.Runs.Rerun)]
    public void Every_collection_read_and_operation_permission_is_independently_required(string operation, string omitted)
    {
        var current = Context(operation);
        current = WithPermissions(current, current.Permissions.Where(value => value != omitted));
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation));
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public void The_other_operation_permission_does_not_authorize_this_operation(string operation)
    {
        var current = WithPermissions(Context(operation), BasePermissions.Append(
            operation == "Retry" ? P.Runs.Rerun : P.Runs.Retry));
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("retry")]
    [InlineData("RERUN")]
    [InlineData("Retry ")]
    [InlineData("Manual")]
    [InlineData("Cancel")]
    public void Only_the_two_exact_server_operation_values_can_admit(string? operation)
    {
        var current = WithPermissions(Context("Retry"), BasePermissions.Concat([P.Runs.Retry, P.Runs.Rerun]));
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation!));
    }

    [Theory]
    [InlineData("Retry", "*")]
    [InlineData("Retry", "artimation.runs.*")]
    [InlineData("Retry", "artimation.run")]
    [InlineData("Retry", "ARTIMATION.RUNS.RETRY")]
    [InlineData("Rerun", "*")]
    [InlineData("Rerun", "artimation.runs.*")]
    [InlineData("Rerun", "artimation.run")]
    [InlineData("Rerun", "ARTIMATION.RUNS.RERUN")]
    public void Legacy_wildcard_and_case_variant_permissions_cannot_replace_the_granular_operation(string operation, string substitute)
    {
        var current = WithPermissions(Context(operation), BasePermissions.Append(substitute));
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation));
    }

    [Theory]
    [InlineData("Retry", "wrong-target")]
    [InlineData("Retry", "missing-actor")]
    [InlineData("Retry", "direct-foreign-actor")]
    [InlineData("Retry", "direct-grant")]
    [InlineData("Retry", "provider-no-grant")]
    [InlineData("Retry", "provider-same-actor")]
    [InlineData("Retry", "external-grant")]
    [InlineData("Retry", "foreign-assessment")]
    [InlineData("Retry", "omitted-scoped-assessment")]
    [InlineData("Rerun", "wrong-target")]
    [InlineData("Rerun", "missing-actor")]
    [InlineData("Rerun", "direct-foreign-actor")]
    [InlineData("Rerun", "direct-grant")]
    [InlineData("Rerun", "provider-no-grant")]
    [InlineData("Rerun", "provider-same-actor")]
    [InlineData("Rerun", "external-grant")]
    [InlineData("Rerun", "foreign-assessment")]
    [InlineData("Rerun", "omitted-scoped-assessment")]
    public void A_continuation_cannot_expand_actor_target_grant_or_assessment_authority(string operation, string mutation)
    {
        var current = Context(operation);
        current = WithPermissions(current, current.Permissions.Append(ArtyPermissions.Assessment.View));
        var target = current.TargetOrganizationId;
        Guid? assessment = null;
        switch (mutation)
        {
            case "wrong-target": current = current with { TargetOrganizationId = Guid.NewGuid() }; break;
            case "missing-actor": current = current with { ActorOrganizationId = null }; break;
            case "direct-foreign-actor": current = current with { ActorOrganizationId = Guid.NewGuid() }; break;
            case "direct-grant": current = current with { AccessGrantId = Guid.NewGuid() }; break;
            case "provider-no-grant": current = current with
                { AccessPath = AccessPath.ProviderDelegated, ActorOrganizationId = Guid.NewGuid() }; break;
            case "provider-same-actor": current = current with
                { AccessPath = AccessPath.ProviderDelegated, AccessGrantId = Guid.NewGuid() }; break;
            case "external-grant": current = current with
                { AccessPath = AccessPath.ExternalGrant, ActorOrganizationId = Guid.NewGuid(),
                    AccessGrantId = Guid.NewGuid(), Designation = AccessDesignation.Assessor }; break;
            case "foreign-assessment": current = current with { AssessmentId = Guid.NewGuid() }; assessment = Guid.NewGuid(); break;
            case "omitted-scoped-assessment": current = current with { AssessmentId = Guid.NewGuid() }; break;
            default: throw new InvalidOperationException("Unknown authority mutation.");
        }
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.RequireContinuation(current, target, assessment, operation));
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public void An_absent_current_security_context_cannot_continue_a_historical_run(string operation)
    {
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.RequireContinuation(null, Guid.NewGuid(), null, operation));
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public void Exact_assessment_context_with_assessment_view_preserves_admission_authority(string operation)
    {
        var assessment = Guid.NewGuid();
        var current = Context(operation);
        current = WithPermissions(current, current.Permissions.Append(ArtyPermissions.Assessment.View))
            with { AssessmentId = assessment };
        var actor = ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, assessment, operation);
        Assert.Equal(current.UserId, actor.UserId); Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public void Selecting_an_assessment_requires_its_read_permission(string operation)
    {
        var current = Context(operation);
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, Guid.NewGuid(), operation));
    }

    [Theory]
    [InlineData("Retry", P.Script.View)]
    [InlineData("Retry", P.Script.Execute)]
    [InlineData("Rerun", P.Script.View)]
    [InlineData("Rerun", P.Script.Execute)]
    public void A_verified_script_plan_requires_both_script_view_and_execute(string operation, string omitted)
    {
        var current = Context(operation);
        current = WithPermissions(current, current.Permissions.Concat([P.Script.View, P.Script.Execute]).Where(value => value != omitted));
        Assert.Throws<UnauthorizedAccessException>(() =>
            ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation, requiresScript: true));
        var nonScript = ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation);
        Assert.Equal(current.UserId, nonScript.UserId);
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public void Exact_script_permissions_admit_the_verified_script_continuation(string operation)
    {
        var current = Context(operation);
        current = WithPermissions(current, current.Permissions.Concat([P.Script.View, P.Script.Execute]));
        var actor = ArtimationRunAdmissionAuthority.RequireContinuation(current, current.TargetOrganizationId, null, operation, requiresScript: true);
        Assert.Equal(current.UserId, actor.UserId); Assert.Equal(current.TargetOrganizationId, actor.TargetOrganizationId);
    }

    [Theory]
    [InlineData("parentJobId")]
    [InlineData("actorOrganizationId")]
    [InlineData("targetOrganizationId")]
    [InlineData("userId")]
    [InlineData("accessPath")]
    [InlineData("accessGrantId")]
    [InlineData("assessmentId")]
    [InlineData("artifactDefinitionVersionId")]
    [InlineData("artimationVersionId")]
    [InlineData("connectionVersionId")]
    [InlineData("executionBindingId")]
    [InlineData("executionId")]
    [InlineData("runnerInstanceId")]
    [InlineData("leaseToken")]
    [InlineData("credentialReference")]
    [InlineData("clientSecret")]
    [InlineData("source")]
    [InlineData("initialVariablesJson")]
    [InlineData("schedulingLimits")]
    [InlineData("operationKind")]
    public void Public_continuation_payload_rejects_caller_selected_authority_versions_runtime_and_secret_fields(string field)
    {
        var payload = ValidRequest();
        payload[field] = new { id = Guid.NewGuid(), value = "untrusted", credentialReference = "secretref:forbidden" };
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ArtimationJobEndpoints.RunContinuationRequest>(
            JsonSerializer.Serialize(payload, WebJson), WebJson));
    }

    [Fact]
    public void Public_continuation_payload_contains_only_the_parent_token_and_client_idempotency_key()
    {
        var payload = ValidRequest();
        var request = JsonSerializer.Deserialize<ArtimationJobEndpoints.RunContinuationRequest>(
            JsonSerializer.Serialize(payload, WebJson), WebJson)!;
        Assert.Equal((Guid)payload["expectedConcurrencyToken"], request.ExpectedConcurrencyToken);
        Assert.Equal("continuation-authority-acceptance", request.IdempotencyKey);
        using var roundtrip = JsonDocument.Parse(JsonSerializer.Serialize(request, WebJson));
        Assert.Equal(new[] { "expectedConcurrencyToken", "idempotencyKey" },
            roundtrip.RootElement.EnumerateObject().Select(value => value.Name).OrderBy(value => value, StringComparer.Ordinal));
    }

    private static Dictionary<string, object> ValidRequest() => new()
    {
        ["expectedConcurrencyToken"] = Guid.NewGuid(),
        ["idempotencyKey"] = "continuation-authority-acceptance"
    };
    private static string Permission(string operation) => operation == "Retry" ? P.Runs.Retry : P.Runs.Rerun;
    private static ActiveSecurityContext Context(string operation)
    {
        var target = Guid.NewGuid();
        return new(Guid.NewGuid(), target, target, null, AccessPath.DirectMember, null, null,
            new HashSet<string>(BasePermissions.Append(Permission(operation)), StringComparer.Ordinal));
    }
    private static ActiveSecurityContext WithPermissions(ActiveSecurityContext current, IEnumerable<string> permissions) =>
        current with { Permissions = new HashSet<string>(permissions, StringComparer.Ordinal) };
}
