namespace Arty.Contracts.Identity;

public sealed class WorkspaceContextResponse
{
    public Guid TargetOrganizationId { get; set; }

    public string TargetOrganizationName { get; set; } = string.Empty;

    public string TargetOrganizationSlug { get; set; } = string.Empty;

    public Guid? ActorOrganizationId { get; set; }

    public string? ActorOrganizationName { get; set; }

    public string Role { get; set; } = string.Empty;

    public string AccessPath { get; set; } = string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }
}