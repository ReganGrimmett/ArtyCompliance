using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Assessments;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class AssessmentWorkflowEndpoints
{
    public static void MapAssessmentWorkflowEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow");

        group.MapGet(
            "",
            GetAsync)
            .RequirePermission(
                "assessment.view");

        group.MapGet(
            "/history",
            GetHistoryAsync)
            .RequirePermission(
                "assessment.view");

        group.MapPost(
            "/transition",
            TransitionAsync)
            .RequirePermission(
                "assessment.manage");

        group.MapPost(
            "/approve",
            ApproveAsync)
            .RequirePermission(
                "assessment.manage");

        group.MapPost(
            "/reopen",
            ReopenAsync)
            .RequirePermission(
                "assessment.manage");

        group.MapPost(
            "/archive",
            ArchiveAsync)
            .RequirePermission(
                "assessment.manage");

        group.MapPost(
            "/restore",
            RestoreAsync)
            .RequirePermission(
                "assessment.manage");
    }

    private static async Task<IResult>
        GetAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(
            new
            {
                assessment.Id,
                assessment.WorkflowState,
                assessment.WorkflowSequenceNumber,
                assessment.WorkflowStateChangedAtUtc,
                assessment.ArchivedFromWorkflowState,
                assessment.IsFinalized,
                assessment.FinalizedAtUtc,
                assessment.FinalizedByUserId,
                assessment.ReopenedAtUtc,
                assessment.ReopenedByUserId,
                assessment.VersionNumber,
                assessment.ConcurrencyToken,

                AvailableTransitions =
                    assessment.WorkflowState ==
                        AssessmentWorkflowStates.Approved
                        ? Array.Empty<string>()
                        : AssessmentWorkflowStateMachine
                            .GetAllowedTransitions(
                                assessment.WorkflowState)
            });
    }

    private static async Task<IResult>
        GetHistoryAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessmentExists =
            await db.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken);

        if (!assessmentExists)
        {
            return Results.NotFound();
        }

        var history =
            await db.AssessmentWorkflowTransitions
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .OrderByDescending(
                    x => x.SequenceNumber)
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(history);
    }

    private static async Task<IResult>
        TransitionAsync(
            Guid organizationId,
            Guid assessmentId,
            AssessmentWorkflowTransitionRequest request,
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
            new AssessmentWorkflowTenantService(db);

        return await ExecuteAsync(
            () =>
                service.TransitionAsync(
                    new TransitionAssessmentWorkflowCommand(
                        organizationId,
                        assessmentId,
                        request.ExpectedConcurrencyToken,
                        request.TargetState,
                        request.Reason,
                        request.Comment,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        ApproveAsync(
            Guid organizationId,
            Guid assessmentId,
            AssessmentWorkflowActionRequest request,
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
            new AssessmentWorkflowTenantService(db);

        return await ExecuteAsync(
            () =>
                service.ApproveAsync(
                    new ApproveAssessmentWorkflowCommand(
                        organizationId,
                        assessmentId,
                        request.ExpectedConcurrencyToken,
                        request.Reason,
                        request.Comment,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        ReopenAsync(
            Guid organizationId,
            Guid assessmentId,
            AssessmentWorkflowReopenRequest request,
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
            new AssessmentWorkflowTenantService(db);

        return await ExecuteAsync(
            () =>
                service.ReopenAsync(
                    new ReopenAssessmentWorkflowCommand(
                        organizationId,
                        assessmentId,
                        request.ExpectedConcurrencyToken,
                        request.Reason,
                        request.Comment,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        ArchiveAsync(
            Guid organizationId,
            Guid assessmentId,
            AssessmentWorkflowActionRequest request,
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
            new AssessmentWorkflowTenantService(db);

        return await ExecuteAsync(
            () =>
                service.ArchiveAsync(
                    new ArchiveAssessmentWorkflowCommand(
                        organizationId,
                        assessmentId,
                        request.ExpectedConcurrencyToken,
                        request.Reason,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        RestoreAsync(
            Guid organizationId,
            Guid assessmentId,
            AssessmentWorkflowActionRequest request,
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
            new AssessmentWorkflowTenantService(db);

        return await ExecuteAsync(
            () =>
                service.RestoreAsync(
                    new RestoreAssessmentWorkflowCommand(
                        organizationId,
                        assessmentId,
                        request.ExpectedConcurrencyToken,
                        request.Reason,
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

        if (!DefinitionSchemaActorContextFactory.TryCreate(
                current,
                organizationId,
                out var actor))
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
            AssessmentWorkflowConcurrencyException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            AssessmentWorkflowValidationException exception)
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
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record AssessmentWorkflowTransitionRequest(
    Guid ExpectedConcurrencyToken,
    string TargetState,
    string? Reason,
    string? Comment);

public sealed record AssessmentWorkflowActionRequest(
    Guid ExpectedConcurrencyToken,
    string? Reason,
    string? Comment);

public sealed record AssessmentWorkflowReopenRequest(
    Guid ExpectedConcurrencyToken,
    string Reason,
    string? Comment);