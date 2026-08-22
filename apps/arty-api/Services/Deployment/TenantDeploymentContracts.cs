using Arty.Application.Deployment;

namespace Arty.Api.Services.Deployment;

public sealed record TenantDeploymentCommand(
    Guid TargetOrganizationId,
    Guid ActorOrganizationId,
    string AccessPath,
    string DeploymentKey);

public sealed record TenantDeploymentResult(
    Guid DeploymentId,
    TenantDeploymentStatus Status);

public interface ITenantDeploymentService
{
    Task<TenantDeploymentResult> RequestAsync(
        TenantDeploymentCommand command,
        CancellationToken cancellationToken);

    Task<TenantDeploymentResult> TransitionAsync(
        Guid deploymentId,
        TenantDeploymentStatus nextStatus,
        Guid actorOrganizationId,
        string accessPath,
        CancellationToken cancellationToken);
}