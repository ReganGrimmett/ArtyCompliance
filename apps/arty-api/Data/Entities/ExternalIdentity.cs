namespace Arty.Api.Data.Identity.Entities;

public class ExternalIdentity
{
    public Guid Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string Provider { get; set; } = string.Empty;

    public string ExternalUserId { get; set; } = string.Empty;

    public string? ExternalTenantId { get; set; }

    public string Email { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}