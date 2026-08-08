namespace Arty.Contracts.Organizations;

public class OrganizationResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;
}