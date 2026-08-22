namespace Arty.Application.Deployment;

public enum TenantDeploymentStatus
{
    Requested = 0,
    Validating = 1,
    Provisioning = 2,
    Initializing = 3,
    Active = 4,
    Failed = 5,
    Cancelled = 6
}

public static class TenantDeploymentTransitions
{
    public static bool CanTransition(
        TenantDeploymentStatus current,
        TenantDeploymentStatus next)
    {
        return (current, next) switch
        {
            (TenantDeploymentStatus.Requested, TenantDeploymentStatus.Validating) => true,
            (TenantDeploymentStatus.Validating, TenantDeploymentStatus.Provisioning) => true,
            (TenantDeploymentStatus.Provisioning, TenantDeploymentStatus.Initializing) => true,
            (TenantDeploymentStatus.Initializing, TenantDeploymentStatus.Active) => true,

            (TenantDeploymentStatus.Requested, TenantDeploymentStatus.Cancelled) => true,

            (TenantDeploymentStatus.Validating, TenantDeploymentStatus.Failed) => true,
            (TenantDeploymentStatus.Provisioning, TenantDeploymentStatus.Failed) => true,
            (TenantDeploymentStatus.Initializing, TenantDeploymentStatus.Failed) => true,

            _ => false
        };
    }
}