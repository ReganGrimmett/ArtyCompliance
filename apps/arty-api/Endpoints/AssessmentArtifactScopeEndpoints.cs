using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Endpoints;
public static partial class ArtifactApplicabilityEndpoints
{
    private static void MapAssessmentArtifactScopeEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/applicability/artifact-scope").EnforceTargetOrganizationBoundary();
        group.MapGet("", ReadArtifactScopeAsync).RequirePermission(ArtyPermissions.Applicability.View).RequirePermission(ArtyPermissions.Assessment.View);
        group.MapPut("", ReplaceArtifactScopeAsync).RequirePermission(ArtyPermissions.Applicability.ManageScope).RequirePermission(ArtyPermissions.Assessment.View);
    }
    private static async Task<ActorResolution> ResolveScopeActorAsync(Guid organizationId, Guid assessmentId, ICurrentSecurityContext security, CancellationToken ct)
    {
        var current = await security.GetCurrentAsync(ct);
        if (current is null) return new(null, Results.Unauthorized());
        if (current.TargetOrganizationId != organizationId || (current.AssessmentId.HasValue && current.AssessmentId != assessmentId)) return new(null, Results.NotFound());
        if (current.AccessPath == AccessPath.ExternalGrant) return new(null, Results.Forbid());
        return DefinitionSchemaActorContextFactory.TryCreate(current, organizationId, out var actor) ? new(actor, null) : new(null, Results.NotFound());
    }
    private static async Task<IResult> ReadArtifactScopeAsync(Guid organizationId, Guid assessmentId, TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct)
    {
        var actor = await ResolveScopeActorAsync(organizationId, assessmentId, security, ct);
        if (actor.Actor is null) return actor.Failure!;
        await using var db = await resolver.CreateAsync(organizationId, ct);
        return await ExecuteAsync(() => new ArtifactApplicabilityTenantService(db).ReadArtifactScopeAsync(organizationId, assessmentId, ct));
    }
    private static async Task<IResult> ReplaceArtifactScopeAsync(Guid organizationId, Guid assessmentId, ReplaceAssessmentArtifactScopeRequest request, TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct)
    {
        var actor = await ResolveScopeActorAsync(organizationId, assessmentId, security, ct);
        if (actor.Actor is null) return actor.Failure!;
        await using var db = await resolver.CreateAsync(organizationId, ct);
        return await ExecuteAsync(() => new ArtifactApplicabilityTenantService(db).ReplaceArtifactScopeAsync(new(organizationId, assessmentId, request.ExpectedConcurrencyToken, request.Selections, actor.Actor), ct));
    }
}
public sealed record ReplaceAssessmentArtifactScopeRequest(Guid ExpectedConcurrencyToken, IReadOnlyList<AssessmentArtifactScopeInput> Selections);