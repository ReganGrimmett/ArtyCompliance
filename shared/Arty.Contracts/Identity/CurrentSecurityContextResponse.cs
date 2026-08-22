namespace Arty.Contracts.Identity;

public sealed class CurrentSecurityContextResponse
{
    public Guid UserId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid? AssessmentId { get; set; }
    public string AccessPath { get; set; } = string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public List<string> Permissions { get; set; } = new();
}
