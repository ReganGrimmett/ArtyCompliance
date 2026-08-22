using Arty.Api.Data.Tenant;
using Arty.Application.Deployment;
using Arty.Api.Data.Tenant.Deployment;

namespace Arty.Api.Services.Deployment;

public sealed class TenantDeploymentService : ITenantDeploymentService
{
    private readonly TenantDbContext _context;

    public TenantDeploymentService(
        TenantDbContext context)
    {
        _context = context;
    }

    public async Task<TenantDeploymentResult> RequestAsync(
        TenantDeploymentCommand command,
        CancellationToken cancellationToken)
    {
        if (command.TargetOrganizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "Target organization is required.");
        }

        if (command.ActorOrganizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "Actor organization is required.");
        }

        if (string.IsNullOrWhiteSpace(command.AccessPath))
        {
            throw new InvalidOperationException(
                "Access path is required.");
        }

        var existing =
            _context.TenantDeploymentRequests
                .SingleOrDefault(x =>
                    x.DeploymentKey == command.DeploymentKey);

        if (existing is not null)
        {
            return new TenantDeploymentResult(
                existing.Id,
                (TenantDeploymentStatus)existing.Status);
        }

        var deployment =
            new TenantDeploymentRequest
            {
                Id = Guid.NewGuid(),
                TargetOrganizationId =
                    command.TargetOrganizationId,
                ActorOrganizationId =
                    command.ActorOrganizationId,
                AccessPath =
                    command.AccessPath,
                DeploymentKey =
                    command.DeploymentKey,
                Status =
                    (int)TenantDeploymentStatus.Requested,
                CreatedUtc =
                    DateTime.UtcNow,
                ModifiedUtc =
                    DateTime.UtcNow
            };

        _context.TenantDeploymentRequests.Add(deployment);

        await _context.SaveChangesAsync(
            cancellationToken);

        return new TenantDeploymentResult(
            deployment.Id,
            TenantDeploymentStatus.Requested);
    }

    public async Task<TenantDeploymentResult> TransitionAsync(
        Guid deploymentId,
        TenantDeploymentStatus nextStatus,
        Guid actorOrganizationId,
        string accessPath,
        CancellationToken cancellationToken)
    {
        var deployment =
            await _context.TenantDeploymentRequests
                .FindAsync(
                    [deploymentId],
                    cancellationToken);

        if (deployment is null)
        {
            throw new InvalidOperationException(
                "Deployment was not found.");
        }

        var current =
            (TenantDeploymentStatus)deployment.Status;

        if (!TenantDeploymentTransitions.CanTransition(
            current,
            nextStatus))
        {
            throw new InvalidOperationException(
                "Invalid deployment transition.");
        }

        _context.TenantDeploymentHistory.Add(
            new TenantDeploymentHistory
            {
                Id = Guid.NewGuid(),
                TenantDeploymentRequestId =
                    deployment.Id,
                PreviousStatus =
                    deployment.Status,
                NewStatus =
                    (int)nextStatus,
                ActorOrganizationId =
                    actorOrganizationId,
                AccessPath =
                    accessPath,
                CreatedUtc =
                    DateTime.UtcNow
            });

        deployment.Status =
            (int)nextStatus;

        deployment.ModifiedUtc =
            DateTime.UtcNow;

        await _context.SaveChangesAsync(
            cancellationToken);

        return new TenantDeploymentResult(
            deployment.Id,
            nextStatus);
    }
}