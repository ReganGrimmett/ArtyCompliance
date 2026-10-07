using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Endpoints;
public static class AssessmentArtimationCollectionEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record SelectionRequest(string IdempotencyKey, IReadOnlyList<Guid> ArtifactIds);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ConnectionRequest(Guid ExpectedConcurrencyToken, Guid ConnectionId);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ArtifactRequest(string IdempotencyKey, Guid? AssessmentId);
    public sealed record ArtifactChoice(Guid TargetOrganizationId, AssessmentCollectionChoice Item, IReadOnlyList<ArtifactCollectionAssessmentChoice> Assessments);
    public sealed record ItemResult(Guid ArtifactId, ArtimationRunAdmissionResult? Admission, string? FailureCode);
    public sealed record SelectionResult(Guid TargetOrganizationId, Guid AssessmentId, IReadOnlyList<ItemResult> Items);
    public static void MapAssessmentArtimationCollectionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artimation-collection").EnforceTargetOrganizationBoundary();
        group.MapGet("", async (Guid organizationId, Guid assessmentId, TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct) =>
            await Execute(async () => {
                var current = await Current(security, organizationId, assessmentId, ct);
                await using var db = await resolver.CreateAsync(organizationId, ct);
                return Results.Ok(await new AssessmentArtimationCollectionResolver(db).ReadAsync(organizationId, assessmentId, current, ct));
            })).RequirePermission(P.Collection.Collect).RequirePermission(ArtyPermissions.Assessment.View);
        group.MapGet("/evidence-status", async (Guid organizationId, Guid assessmentId, TenantDbContextResolver resolver,
            ICurrentSecurityContext security, CancellationToken ct) => await Execute(async () => {
                var current = await Current(security, organizationId, assessmentId, ct);
                await using var db = await resolver.CreateAsync(organizationId, ct);
                return Results.Ok(await new AssessmentArtimationCollectionResolver(db)
                    .ReadEvidenceStatusesAsync(organizationId, assessmentId, current, ct));
            })).RequirePermission(ArtyPermissions.Artifact.View).RequirePermission(ArtyPermissions.Assessment.View);        group.MapPost("", async (Guid organizationId, Guid assessmentId, SelectionRequest request, TenantDbContextResolver resolver,
            ICurrentSecurityContext security, ArtimationRunAdmissionService admission, CancellationToken ct) =>
            await Execute(async () => {
                var current = await Current(security, organizationId, assessmentId, ct);
                var ids = request.ArtifactIds?.ToArray() ?? [];
                if (string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Length > 128 || ids.Length > 100 ||
                    ids.Any(x => x == Guid.Empty) || ids.Distinct().Count() != ids.Length)
                    return Results.BadRequest();
                if (ids.Length is < 1 or > 100) return Results.BadRequest();
                if (ids.Length > 1 && !current.HasPermission(P.Collection.BulkCollect)) throw new UnauthorizedAccessException();
                var items = new List<ItemResult>();
                foreach (var id in ids.OrderBy(x => x))
                {
                    // Every selected Artifact has an independent owned tenant transaction and deterministic durable receipt.
                    await using var db = await resolver.CreateAsync(organizationId, ct);
                    var key = ArtimationFingerprint.ComputeObject(new { request.IdempotencyKey, artifactId = id, assessmentId, target = organizationId });
                    try { items.Add(new(id, await admission.AdmitAssessmentArtifactAsync(db, organizationId, assessmentId, id, key, current, ct), null)); }
                    catch (ArtimationRunAdmissionException error) { items.Add(new(id, null, error.Code)); }
                    catch (ArtimationPolicyException error) { items.Add(new(id, null, error.Code)); }
                    catch (ArtimationNotFoundException) { items.Add(new(id, null, "artimation.collection.source_unavailable")); }
                    catch (UnauthorizedAccessException) { items.Add(new(id, null, "artimation.collection.permission_denied")); }
                    catch (ArtimationConnectionAuthorityUnavailableException) { items.Add(new(id, null, "artimation.collection.authority_unavailable")); }
                }
                return Results.Ok(new SelectionResult(organizationId, assessmentId, items));
            })).RequirePermission(P.Collection.Collect).RequirePermission(ArtyPermissions.Assessment.View);
        var artifactCollection = app.MapGroup("/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/automation-ui/collect").EnforceTargetOrganizationBoundary();
        artifactCollection.MapGet("", async (Guid organizationId, Guid artifactId, TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct) =>
            await Execute(async () => { var current = await Current(security, organizationId, null, ct); await using var db = await resolver.CreateAsync(organizationId, ct);
                var readiness = await new AssessmentArtimationCollectionResolver(db).ReadArtifactCollectionAsync(organizationId, artifactId, current, ct);
                return Results.Ok(new ArtifactChoice(organizationId, readiness.Item, readiness.Assessments)); }))
            .RequirePermission(P.Collection.Collect).RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);
        artifactCollection.MapPost("", async (Guid organizationId, Guid artifactId, ArtifactRequest request, TenantDbContextResolver resolver,
            ICurrentSecurityContext security, ArtimationRunAdmissionService admission, CancellationToken ct) =>
            await Execute(async () => { var current = await Current(security, organizationId, null, ct);
                if (string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Length > 128) return Results.BadRequest();
                await using var db = await resolver.CreateAsync(organizationId, ct);
                var selectedAssessmentId = await new AssessmentArtimationCollectionResolver(db)
                    .ResolveArtifactAssessmentAsync(organizationId, artifactId, request.AssessmentId, current, ct);
                var key = ArtimationFingerprint.ComputeObject(new { request.IdempotencyKey, artifactId, assessmentId = selectedAssessmentId,
                    target = organizationId, operation = "ArtifactCollect" });
                return Results.Ok(await admission.AdmitConfiguredArtifactAsync(db, organizationId, selectedAssessmentId, artifactId, key, current, ct)); }))
            .RequirePermission(P.Collection.Collect).RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);
        var defaults = app.MapGroup("/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/automation-ui/collection-connection").EnforceTargetOrganizationBoundary();
        defaults.MapGet("", async (Guid organizationId, Guid artifactId, TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken ct) =>
            await Execute(async () => { var current = await Current(security, organizationId, null, ct); await using var db = await resolver.CreateAsync(organizationId, ct);
                return Results.Ok(await new ArtifactAutomationExperienceTenantService(db).ReadCollectionConnectionAsync(organizationId, artifactId, current, ct)); }))
            .RequirePermission(P.Automation.View).RequirePermission(P.Connection.View).RequirePermission(ArtyPermissions.Artifact.View);
        defaults.MapPut("", async (Guid organizationId, Guid artifactId, ConnectionRequest request, TenantDbContextResolver resolver,
            ICurrentSecurityContext security, IArtimationConnectionExecutionAuthority authority, CancellationToken ct) =>
            await Execute(async () => { var current = await Current(security, organizationId, null, ct); await using var db = await resolver.CreateAsync(organizationId, ct);
                return Results.Ok(await new ArtifactAutomationExperienceTenantService(db).SetCollectionConnectionAsync(organizationId, artifactId,
                    request.ExpectedConcurrencyToken, request.ConnectionId, authority, current, ct)); }))
            .RequirePermission(P.Automation.Edit).RequirePermission(P.Connection.View).RequirePermission(ArtyPermissions.Artifact.Upload).RequirePermission(ArtyPermissions.Artifact.View);
    }
    private static async Task<ActiveSecurityContext> Current(ICurrentSecurityContext security, Guid target, Guid? assessment, CancellationToken ct)
    {
        var current = await security.GetCurrentAsync(ct) ?? throw new UnauthorizedAccessException();
        if (current.TargetOrganizationId != target || current.AssessmentId.HasValue && current.AssessmentId != assessment) throw new UnauthorizedAccessException();
        return current;
    }
    private static async Task<IResult> Execute(Func<Task<IResult>> operation)
    {
        try { return await operation(); }
        catch (UnauthorizedAccessException) { return Results.Forbid(); }
        catch (ArtimationRunAdmissionException e) { return Results.Problem(statusCode:e.StatusCode, title:e.Code, detail:e.Message); }
        catch (OrganizationArtifactTenantException e) { return Results.Problem(statusCode:e.StatusCode, title:e.Code); }
        catch (ArtifactApplicabilityValidationException e) { return Results.Problem(statusCode:409, title:e.Code); }
        catch (ArtimationNotFoundException) { return Results.NotFound(); }
        catch (ArtimationPolicyException e) { return Results.Problem(statusCode:409, title:e.Code, detail:e.Message); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException) { return Results.Conflict(); }
        catch (ArtimationConnectionAuthorityUnavailableException) { return Results.Problem(statusCode:503, title:"artimation.collection.authority_unavailable"); }
    }
}