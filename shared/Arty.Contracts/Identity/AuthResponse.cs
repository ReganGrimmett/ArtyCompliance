namespace Arty.Contracts.Identity;

public class AuthResponse
{
    public string UserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;


    public List<UserOrganizationResponse> Organizations { get; set; } = new();


    public List<string> Permissions { get; set; } = new();
}


public class UserOrganizationResponse
{
    public Guid OrganizationId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}