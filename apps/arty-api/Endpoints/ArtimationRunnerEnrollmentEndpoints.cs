using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationRunnerEnrollmentEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record EnrollRunnerWorkloadRequest(Guid RunnerInstanceId, string RunnerType, string ScopeType,
        string[] AllowedCloudEnvironments, string ApplicationVersion, string BuildSha256, int ProtocolVersion,
        int MaxConcurrentJobs, string AuthorityProfileKey, string Issuer, Guid TenantId,
        Guid ServicePrincipalObjectId, Guid ApplicationId, Guid? ExpectedRegistrationToken = null);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record DisableRunnerWorkloadRequest(Guid ExpectedConcurrencyToken);

    public static void MapArtimationRunnerEnrollmentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/artimation/runners")
            .EnforceTargetOrganizationBoundary();
        group.MapPost("", async (Guid organizationId, EnrollRunnerWorkloadRequest request,
            ArtimationRunnerEnrollmentService service, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
            await ArtimationRunnerOperationEndpoints.ExecuteAsync(async () =>
            {
                var current = await security.GetCurrentAsync(cancellationToken);
                var command = new EnrollArtimationRunnerWorkloadCommand(new ArtimationRunnerRegistrationDraft(
                    request.RunnerInstanceId, request.RunnerType, request.ScopeType, organizationId,
                    request.AllowedCloudEnvironments, request.ApplicationVersion, request.BuildSha256,
                    request.ProtocolVersion, request.MaxConcurrentJobs), request.AuthorityProfileKey, request.Issuer,
                    request.TenantId, request.ServicePrincipalObjectId, request.ApplicationId, request.ExpectedRegistrationToken);
                return Results.Ok(await service.EnrollAsync(organizationId, command, current, cancellationToken));
            })).RequirePermission(ArtyPermissions.Artimation.Runner.Admin);
        group.MapPost("/{runnerInstanceId:guid}/workload-disable", async (Guid organizationId, Guid runnerInstanceId,
            DisableRunnerWorkloadRequest request, ArtimationRunnerEnrollmentService service,
            ICurrentSecurityContext security, CancellationToken cancellationToken) =>
            await ArtimationRunnerOperationEndpoints.ExecuteAsync(async () => Results.Ok(await service.DisableAsync(
                organizationId, runnerInstanceId, request.ExpectedConcurrencyToken,
                await security.GetCurrentAsync(cancellationToken), cancellationToken))))
            .RequirePermission(ArtyPermissions.Artimation.Runner.Admin);
    }
}