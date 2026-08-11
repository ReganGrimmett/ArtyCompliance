namespace Arty.Contracts.Identity;

public sealed class SecurityContextResponse
{
    // Existing compatibility fields.
    public Guid OrganizationId { get; set; }

    public string OrganizationName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public List<string> Permissions { get; set; } = new();

    // Full workspace security context.
    public Guid TargetOrganizationId { get; set; }

    public string TargetOrganizationName { get; set; } = string.Empty;

    public Guid? ActorOrganizationId { get; set; }

    public string? ActorOrganizationName { get; set; }

    public string AccessPath { get; set; } = string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }
}