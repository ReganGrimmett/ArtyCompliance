using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Auditing;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationJobEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ManualRunRequest(
        Guid ArtifactDefinitionId, Guid ArtifactDefinitionVersionId,
        Guid ConnectionId, Guid ConnectionVersionId, Guid? AssessmentId,
        string IdempotencyKey, int? MaxAttempts = null, int? RetryBaseDelaySeconds = null,
        int? TimeoutSeconds = null, string InitialVariablesJson = "{}",
        ManualRunLimitsRequest? SchedulingLimits = null);

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ManualRunLimitsRequest(
        int MaximumInvocations = 10000, int MaximumNodeVisits = 100000,
        int MaximumConcurrency = 8, int MaximumExecutionSeconds = 600,
        int MaximumPayloadBytes = 65536)
    {
        public Arty.Application.Artimation.Workflow.ArtimationSchedulingLimits ToLimits() => new(
            MaximumInvocations, MaximumNodeVisits, MaximumConcurrency,
            MaximumExecutionSeconds, MaximumPayloadBytes);
    }
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record RunContinuationRequest(Guid ExpectedConcurrencyToken, string IdempotencyKey);

    public sealed record CreateJobRequest(
        Guid ExecutionBindingId,
        string IdempotencyKey,
        int? MaxAttempts,
        int? RetryBaseDelaySeconds,
        int? TimeoutSeconds);

    public sealed record CancelJobRequest(
        Guid ExpectedConcurrencyToken);

    public static void MapArtimationJobEndpoints(
        this WebApplication app)
    {
        // STEP241C1_CANONICAL_TARGET_BOUNDARY
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/artimation/jobs")
            .EnforceTargetOrganizationBoundary();

        group.MapPost("/{jobId:guid}/retry", async (Guid organizationId, Guid jobId, RunContinuationRequest request,
            TenantDbContextResolver resolver, ICurrentSecurityContext securityContext, ISecurityAuditWriter auditWriter,
            ArtimationRunAdmissionService service, CancellationToken cancellationToken) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(securityContext, organizationId, cancellationToken);
                ArtimationRunAdmissionAuthority.RequireContinuation(current, organizationId, current.AssessmentId, "Retry");
                await using var db = await resolver.CreateAsync(organizationId, cancellationToken);
                var result = await service.AdmitRetryAsync(db, organizationId,
                    new RetryArtimationRunCommand(jobId, request.ExpectedConcurrencyToken, request.IdempotencyKey), current, cancellationToken);
                await WriteContinuationAuditAsync(auditWriter, current, jobId, "Retry", result, cancellationToken);
                return Results.Ok(result);
            })).RequirePermission(ArtyPermissions.Artimation.Runs.Retry);

        group.MapPost("/{jobId:guid}/rerun", async (Guid organizationId, Guid jobId, RunContinuationRequest request,
            TenantDbContextResolver resolver, ICurrentSecurityContext securityContext, ISecurityAuditWriter auditWriter,
            ArtimationRunAdmissionService service, CancellationToken cancellationToken) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(securityContext, organizationId, cancellationToken);
                ArtimationRunAdmissionAuthority.RequireContinuation(current, organizationId, current.AssessmentId, "Rerun");
                await using var db = await resolver.CreateAsync(organizationId, cancellationToken);
                var result = await service.AdmitRerunAsync(db, organizationId,
                    new RerunArtimationRunCommand(jobId, request.ExpectedConcurrencyToken, request.IdempotencyKey), current, cancellationToken);
                await WriteContinuationAuditAsync(auditWriter, current, jobId, "Rerun", result, cancellationToken);
                return Results.Ok(result);
            })).RequirePermission(ArtyPermissions.Artimation.Runs.Rerun);

        group.MapPost("/manual", async (Guid organizationId, ManualRunRequest request,
            TenantDbContextResolver resolver, ICurrentSecurityContext securityContext,
            ISecurityAuditWriter auditWriter, ArtimationRunAdmissionService service, CancellationToken cancellationToken) =>
            await ExecuteAsync(async () =>
            {
                var current = await RequireCurrentAsync(securityContext, organizationId, cancellationToken);
                ArtimationRunAdmissionAuthority.Require(current, organizationId, request.AssessmentId);
                await using var db = await resolver.CreateAsync(organizationId, cancellationToken);
                var result = await service.AdmitManualAsync(db, organizationId,
                    new AdmitManualArtimationRunCommand(request.ArtifactDefinitionId,
                        request.ArtifactDefinitionVersionId, request.ConnectionId, request.ConnectionVersionId,
                        request.AssessmentId, request.IdempotencyKey, request.MaxAttempts,
                        request.RetryBaseDelaySeconds, request.TimeoutSeconds, request.InitialVariablesJson,
                        request.SchedulingLimits?.ToLimits()), current, cancellationToken);
                if (!result.WasReplay)
                {
                    await auditWriter.WriteAsync(new SecurityAuditWriteRequest(
                        SecurityAuditEventTypes.ArtimationJobQueued, SecurityAuditOutcomes.Succeeded,
                        UserId: current.UserId.ToString(), TargetOrganizationId: current.TargetOrganizationId,
                        ActorOrganizationId: current.ActorOrganizationId, AccessPath: current.AccessPath.ToString(),
                        Designation: current.Designation?.ToString(), AccessGrantId: current.AccessGrantId,
                        Permission: ArtyPermissions.Artimation.Collection.Collect,
                        Reason: $"AdmissionId={result.AdmissionId};JobId={result.Job.Id};ExecutionId={result.Job.ExecutionId}"), cancellationToken);
                }
                return Results.Ok(result);
            }))
            .RequirePermission(ArtyPermissions.Artimation.Collection.Collect);

        group.MapGet(
                "",
                async (
                    Guid organizationId,
                    int take,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    ArtimationJobTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var current = await RequireCurrentAsync(securityContext, organizationId, cancellationToken);
                            var actor = ArtimationRequestActorResolver.Require(current, organizationId);

                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service.ListAsync(
                                    db,
                                    organizationId,
                                    actor,
                                    take,
                                    cancellationToken, current.AssessmentId));
                        }))
            .RequirePermission(
                ArtyPermissions.Artimation.Runs.View);


        group.MapGet(
                "/{jobId:guid}",
                async (
                    Guid organizationId,
                    Guid jobId,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    ArtimationJobTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var current = await RequireCurrentAsync(securityContext, organizationId, cancellationToken);
                            var actor = ArtimationRequestActorResolver.Require(current, organizationId);

                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service.GetAsync(
                                    db,
                                    organizationId,
                                    jobId,
                                    actor,
                                    cancellationToken, current.AssessmentId, includeArtifactOrigin: current.HasPermission(ArtyPermissions.Artifact.View) || current.HasPermission(ArtyPermissions.Artimation.Evidence.View)));
                        }))
            .RequirePermission(
                ArtyPermissions.Artimation.Runs.View);

        group.MapPost(
                "",
                async (
                    Guid organizationId,
                    CreateJobRequest request,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    ISecurityAuditWriter auditWriter,
                    ArtimationJobTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var current =
                                await RequireCurrentAsync(
                                    securityContext,
                                    organizationId,
                                    cancellationToken);

                            var actor =
                                ArtimationRequestActorResolver.Require(current, organizationId);

                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            var created =
                                await service.CreateAsync(
                                    db,
                                    organizationId,
                                    new CreateArtimationJobCommand(
                                        request.ExecutionBindingId,
                                        request.IdempotencyKey,
                                        request.MaxAttempts,
                                        request.RetryBaseDelaySeconds,
                                        request.TimeoutSeconds,
                                        actor) { AssessmentScopeId = current.AssessmentId },
                                    cancellationToken);

                            await auditWriter.WriteAsync(
                                new SecurityAuditWriteRequest(
                                    SecurityAuditEventTypes
                                        .ArtimationJobQueued,
                                    SecurityAuditOutcomes
                                        .Succeeded,
                                    UserId:
                                        current.UserId
                                            .ToString(),
                                    TargetOrganizationId:
                                        current
                                            .TargetOrganizationId,
                                    ActorOrganizationId:
                                        current
                                            .ActorOrganizationId,
                                    AccessPath:
                                        current.AccessPath
                                            .ToString(),
                                    Designation:
                                        current.Designation?
                                            .ToString(),
                                    AccessGrantId:
                                        current.AccessGrantId,
                                    Permission:
                                        ArtyPermissions
                                            .Artimation.Collection.Collect,
                                    Reason:
                                        $"JobId={created.Id};ExecutionId={created.ExecutionId}"),
                                cancellationToken);

                            return Results.Ok(created);
                        }))
            .RequirePermission(
                ArtyPermissions.Artimation.Collection.Collect);

        group.MapPost(
                "/{jobId:guid}/cancel",
                async (
                    Guid organizationId,
                    Guid jobId,
                    CancelJobRequest request,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    ISecurityAuditWriter auditWriter,
                    ArtimationJobTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var current =
                                await RequireCurrentAsync(
                                    securityContext,
                                    organizationId,
                                    cancellationToken);

                            var actor =
                                ArtimationRequestActorResolver.Require(current, organizationId);

                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            var result =
                                await service.CancelAsync(
                                    db,
                                    organizationId,
                                    new CancelArtimationJobCommand(
                                        jobId,
                                        request
                                            .ExpectedConcurrencyToken,
                                        actor) { AssessmentScopeId = current.AssessmentId },
                                    cancellationToken);

                            await auditWriter.WriteAsync(
                                new SecurityAuditWriteRequest(
                                    SecurityAuditEventTypes
                                        .ArtimationJobCancellationRequested,
                                    SecurityAuditOutcomes
                                        .Succeeded,
                                    UserId:
                                        current.UserId
                                            .ToString(),
                                    TargetOrganizationId:
                                        current
                                            .TargetOrganizationId,
                                    ActorOrganizationId:
                                        current
                                            .ActorOrganizationId,
                                    AccessPath:
                                        current.AccessPath
                                            .ToString(),
                                    Designation:
                                        current.Designation?
                                            .ToString(),
                                    AccessGrantId:
                                        current.AccessGrantId,
                                    Permission:
                                        ArtyPermissions.Artimation.Runs.Cancel,
                                    Reason:
                                        $"JobId={result.Id};State={result.State}"),
                                cancellationToken);

                            return Results.Ok(result);
                        }))
            .RequirePermission(
                ArtyPermissions.Artimation.Runs.Cancel);
    }

    private static async Task WriteContinuationAuditAsync(ISecurityAuditWriter auditWriter, ActiveSecurityContext current,
        Guid parentJobId, string operationKind, ArtimationRunAdmissionResult result, CancellationToken cancellationToken)
    {
        if (result.WasReplay) return;
        await auditWriter.WriteAsync(new SecurityAuditWriteRequest(
            SecurityAuditEventTypes.ArtimationJobQueued, SecurityAuditOutcomes.Succeeded,
            UserId: current.UserId.ToString(), TargetOrganizationId: current.TargetOrganizationId,
            ActorOrganizationId: current.ActorOrganizationId, AccessPath: current.AccessPath.ToString(),
            Designation: current.Designation?.ToString(), AccessGrantId: current.AccessGrantId,
            Permission: operationKind == "Retry" ? ArtyPermissions.Artimation.Runs.Retry : ArtyPermissions.Artimation.Runs.Rerun,
            Reason: $"Operation={operationKind};ParentJobId={parentJobId};AdmissionId={result.AdmissionId};JobId={result.Job.Id};ExecutionId={result.Job.ExecutionId}"),
            cancellationToken);
    }

    private static async Task<ArtimationActorContext>
        RequireActorAsync(
            ICurrentSecurityContext securityContext,
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await RequireCurrentAsync(
                securityContext,
                organizationId,
                cancellationToken);

        return ArtimationRequestActorResolver.Require(
            current,
            organizationId);
    }

    private static async Task<ActiveSecurityContext>
        RequireCurrentAsync(
            ICurrentSecurityContext securityContext,
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (
            current is null ||
            current.TargetOrganizationId !=
                organizationId)
        {
            throw new UnauthorizedAccessException(
                "Access to the requested organization is forbidden.");
        }

        if (current.AssessmentId == Guid.Empty || (current.AssessmentId.HasValue && !current.HasPermission(ArtyPermissions.Assessment.View)))
            throw new UnauthorizedAccessException("The active Assessment is not authorized.");

        return current;
    }


    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (ArtimationRunAdmissionException exception)
        {
            return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: exception.StatusCode);
        }
        catch (
            ArtimationJobTenantException
                exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            ArtimationValidationException
                exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status400BadRequest);
        }
        catch (ArtimationConnectionAuthorityUnavailableException exception)
        {
            return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: 503);
        }
        catch (ArtimationPolicyException exception)
        {
            return Results.Problem(title: exception.Code, detail: exception.Message, statusCode: 409);
        }
        catch (ArtimationNotFoundException)
        {
            return Results.Problem(title: "artimation.job.connection.not_found",
                detail: "The pinned Connection is unavailable in this Target Organization.", statusCode: 404);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status403Forbidden);
        }
    }
}