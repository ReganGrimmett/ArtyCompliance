namespace Arty.Api.Data.Identity.Entities;

public class OrganizationMembership
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid OrganizationId { get; set; }

    public Guid RoleId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}