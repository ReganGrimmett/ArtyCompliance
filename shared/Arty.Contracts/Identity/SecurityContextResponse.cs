namespace Arty.Contracts.Identity;

public sealed class SecurityContextResponse
{
    public Guid OrganizationId { get; set; }

    public string OrganizationName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public List<string> Permissions { get; set; } = new();
}
