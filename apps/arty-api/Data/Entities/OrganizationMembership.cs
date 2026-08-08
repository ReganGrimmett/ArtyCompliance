using Arty.Api.Data.Identity.Entities;

namespace Arty.Api.Data.Entities;

public class OrganizationMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();


    public string UserId { get; set; } = string.Empty;


    public Guid OrganizationId { get; set; }


    public string Role { get; set; } = "Owner";


    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;


    public User User { get; set; } = null!;


    public Organization Organization { get; set; } = null!;
}