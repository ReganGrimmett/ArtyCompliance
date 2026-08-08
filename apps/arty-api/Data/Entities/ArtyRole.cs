namespace Arty.Api.Data.Identity.Entities;

public class ArtyRole
{
    public Guid Id { get; set; } = Guid.NewGuid();


    public string Name { get; set; } = string.Empty;


    public string Description { get; set; } = string.Empty;


    public string Scope { get; set; } = string.Empty;


    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;


    public ICollection<RolePermission> RolePermissions { get; set; }
        = new List<RolePermission>();
}