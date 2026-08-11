namespace Arty.Contracts.Identity;

public sealed class SelectWorkspaceContextRequest
{
    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } = string.Empty;

    public Guid? AccessGrantId { get; set; }
}