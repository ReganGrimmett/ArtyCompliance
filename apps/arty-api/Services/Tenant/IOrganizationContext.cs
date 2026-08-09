namespace Arty.Api.Services.Tenant;

public interface IOrganizationContext
{
    Guid? OrganizationId { get; }

    string? UserId { get; }

    IReadOnlyCollection<string> Permissions { get; }
}