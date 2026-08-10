using Arty.Api.Data.Entities;

namespace Arty.Api.Data.Identity.Entities;

public class UserExternalIdentity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public IdentityProviderType ProviderType { get; set; }

    public string Issuer { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string? ExternalTenantId { get; set; }

    public string? ExternalObjectId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public User User { get; set; } = null!;
}
