using Arty.Api.Data.Identity.Entities;

namespace Arty.Api.Data.Entities;

public class OrganizationMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();


    public string UserId { get; set; } = string.Empty;


    public Guid OrganizationId { get; set; }


    public Guid RoleId { get; set; }


    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;


    public User User { get; set; } = null!;


    public Organization Organization { get; set; } = null!;


    public ArtyRole Role { get; set; } = null!;
}