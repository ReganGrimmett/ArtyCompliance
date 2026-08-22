namespace Arty.Api.Data.Tenant.Deployment;

public sealed class TenantDeploymentRequest
{
    public Guid Id { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } = string.Empty;

    public string DeploymentKey { get; set; } = string.Empty;

    public int Status { get; set; }

    public string? FailureReason { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime ModifiedUtc { get; set; }
}

public sealed class TenantDeploymentHistory
{
    public Guid Id { get; set; }

    public Guid TenantDeploymentRequestId { get; set; }

    public int PreviousStatus { get; set; }

    public int NewStatus { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; }
}