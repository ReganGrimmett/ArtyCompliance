namespace Arty.Api.Data.Identity.Entities;

public class RolePermission
{
    public Guid Id { get; set; } = Guid.NewGuid();


    public Guid RoleId { get; set; }


    public Guid PermissionId { get; set; }


    public ArtyRole Role { get; set; } = null!;


    public Permission Permission { get; set; } = null!;
}