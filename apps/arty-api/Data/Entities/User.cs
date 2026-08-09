using Arty.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace Arty.Api.Data.Identity.Entities;

public class User : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;


    public ICollection<OrganizationMembership> OrganizationMemberships { get; set; }
        = new List<OrganizationMembership>();
}