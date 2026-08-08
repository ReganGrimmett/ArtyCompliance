namespace Arty.Contracts.Identity;

public class AuthResponse
{
    public string UserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;

    public List<OrganizationClaim> Organizations { get; set; } = new();
}


public class OrganizationClaim
{
    public Guid OrganizationId { get; set; }

    public string OrganizationName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}