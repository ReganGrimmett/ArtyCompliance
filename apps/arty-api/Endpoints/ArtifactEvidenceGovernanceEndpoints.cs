using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Api.Services;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Endpoints;

public static class ArtifactEvidenceGovernanceEndpoints
{
    public static void
        MapArtifactEvidenceGovernanceEndpoints(
            this WebApplication app)
    {
        var governance =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/evidence-governance");

        governance.MapGet(
                "/settings",
                GetSettingsAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        governance.MapPut(
                "/settings",
                UpdateSettingsAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        governance.MapGet(
                "/audit",
                GetAuditAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        var assessment =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/evidence");

        assessment.MapGet(
                "/qa-policy",
                GetQaPolicyAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        assessment.MapGet(
                "/reuses",
                ListReusesAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        assessment.MapPost(
                "/reuse",
                ReuseAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Reuse);

        var version =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/evidence");

        version.MapGet(
                "/retention",
                GetRetentionAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        version.MapPut(
                "/retention",
                SetRetentionAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .RetentionManage);

        version.MapGet(
                "/download-eligibility",
                GetDownloadEligibilityAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Download);

        version.MapGet(
                "/external-visibility",
                GetExternalVisibilityAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        version.MapGet(
                "/purge-eligibility",
                GetPurgeEligibilityAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .RetentionManage);
    }

    private static async Task<IResult>
        GetSettingsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.GetSettingsAsync(
                    organizationId,
                    cancellationToken));
    }

    private static async Task<IResult>
        UpdateSettingsAsync(
            Guid organizationId,
            UpdateArtifactEvidenceGovernanceSettingsRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.UpdateSettingsAsync(
                    new UpdateArtifactEvidenceGovernanceSettingsCommand(
                        organizationId,
                        request.RequireArtifactQaApproval,
                        request.HoldArtimationEvidenceForSecurityClearance,
                        request.DefaultRetentionDays,
                        request.ExpectedConcurrencyToken,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        GetAuditAsync(
            Guid organizationId,
            Guid? assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ListAuditAsync(
                    organizationId,
                    assessmentId,
                    cancellationToken));
    }

    private static async Task<IResult>
        GetQaPolicyAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ResolveQaPolicyAsync(
                    organizationId,
                    assessmentId,
                    cancellationToken));
    }

    private static async Task<IResult>
        GetRetentionAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.GetRetentionAsync(
                    organizationId,
                    assessmentId,
                    artifactId,
                    versionId,
                    cancellationToken));
    }

    private static async Task<IResult>
        SetRetentionAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            SetArtifactEvidenceRetentionRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.SetRetentionAsync(
                    new SetArtifactEvidenceRetentionCommand(
                        organizationId,
                        assessmentId,
                        artifactId,
                        versionId,
                        request.RetainUntilUtc,
                        request.LegalHold,
                        request.LegalHoldReason,
                        request.ExpectedConcurrencyToken,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        GetDownloadEligibilityAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        /*
         * Never accept the route as authority for the
         * target. The active Arty security context must
         * agree with it.
         */
        if (
            current.TargetOrganizationId !=
                organizationId
        )
        {
            return Results.NotFound();
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        if (
            current.AccessPath ==
                AccessPath.ExternalGrant
        )
        {
            return await ExecuteAsync(
                () =>
                    service
                        .EvaluateExternalVisibilityAsync(
                            organizationId,
                            assessmentId,
                            artifactId,
                            versionId,
                            DateTime.UtcNow,
                            cancellationToken));
        }

        return await ExecuteAsync(
            () =>
                service.EvaluateDownloadAsync(
                    organizationId,
                    assessmentId,
                    artifactId,
                    versionId,
                    DateTime.UtcNow,
                    cancellationToken));
    }

    private static async Task<IResult>
        GetExternalVisibilityAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.EvaluateExternalVisibilityAsync(
                    organizationId,
                    assessmentId,
                    artifactId,
                    versionId,
                    DateTime.UtcNow,
                    cancellationToken));
    }

    private static async Task<IResult>
        GetPurgeEligibilityAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid artifactId,
            Guid versionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceGovernanceTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.EvaluateRetentionAsync(
                    organizationId,
                    assessmentId,
                    artifactId,
                    versionId,
                    DateTime.UtcNow,
                    cancellationToken));
    }

    private static async Task<IResult>
        ListReusesAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceReuseTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ListForTargetAssessmentAsync(
                    organizationId,
                    assessmentId,
                    cancellationToken));
    }

    private static async Task<IResult>
        ReuseAsync(
            Guid organizationId,
            Guid assessmentId,
            ReuseArtifactEvidenceRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactEvidenceReuseTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ReuseAsync(
                    new ReuseArtifactEvidenceCommand(
                        organizationId,
                        request.SourceAssessmentId,
                        request.SourceArtifactId,
                        request.SourceArtifactVersionId,
                        assessmentId,
                        request
                            .TargetAssessmentArtifactRequirementId,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<ActorResolution>
        ResolveActorAsync(
            Guid organizationId,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return new ActorResolution(
                null,
                Results.Unauthorized());
        }

        if (
            !DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor)
        )
        {
            return new ActorResolution(
                null,
                Results.NotFound());
        }

        return new ActorResolution(
            actor,
            null);
    }

    private static async Task<IResult>
        ExecuteAsync<T>(
            Func<Task<T>> operation)
    {
        try
        {
            return Results.Ok(
                await operation());
        }
        catch (
            ArtifactEvidenceGovernanceConcurrencyException
                exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            ArtifactEvidenceGovernanceValidationException
                exception)
        {
            return Results.BadRequest(
                new
                {
                    error =
                        exception.Message,
                    code =
                        exception.Code
                });
        }
        catch (
            ArtifactEvidenceReuseValidationException
                exception)
        {
            return Results.BadRequest(
                new
                {
                    error =
                        exception.Message,
                    code =
                        exception.Code
                });
        }
        catch (InvalidOperationException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record
    UpdateArtifactEvidenceGovernanceSettingsRequest(
        bool RequireArtifactQaApproval,
        bool HoldArtimationEvidenceForSecurityClearance,
        int? DefaultRetentionDays,
        Guid? ExpectedConcurrencyToken);

public sealed record
    SetArtifactEvidenceRetentionRequest(
        DateTime? RetainUntilUtc,
        bool LegalHold,
        string? LegalHoldReason,
        Guid? ExpectedConcurrencyToken);

public sealed record ReuseArtifactEvidenceRequest(
    Guid SourceAssessmentId,
    Guid SourceArtifactId,
    Guid SourceArtifactVersionId,
    Guid TargetAssessmentArtifactRequirementId);
