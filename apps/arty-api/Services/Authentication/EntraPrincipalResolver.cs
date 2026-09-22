using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Authentication;

public sealed class EntraPrincipalResolver
    : IEntraPrincipalResolver
{
    private readonly IExternalIdentityResolver _externalIdentityResolver;
    private readonly ArtyDbContext? _dbContext;

    // Preserve the original constructor for focused tests and non-DI consumers.
    public EntraPrincipalResolver(
        IExternalIdentityResolver externalIdentityResolver)
        : this(externalIdentityResolver, null)
    {
    }

    public EntraPrincipalResolver(
        IExternalIdentityResolver externalIdentityResolver,
        ArtyDbContext? dbContext)
    {
        _externalIdentityResolver =
            externalIdentityResolver ?? throw new ArgumentNullException(nameof(externalIdentityResolver));
        _dbContext = dbContext;
    }

    public async Task<User?> ResolveUserAsync(
        ClaimsPrincipal principal,
        string issuer,
        CancellationToken cancellationToken = default)
    {
        if (principal.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(issuer))
        {
            return null;
        }

        var subject = principal.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(subject) ||
            ProvisionedEntraIdentitySubject.IsPending(subject))
        {
            return null;
        }

        // Existing mappings always win and preserve the established resolver path.
        var existing = await _externalIdentityResolver.ResolveUserAsync(
            IdentityProviderType.MicrosoftEntra,
            issuer,
            subject,
            cancellationToken);
        if (existing is not null || _dbContext is null)
            return existing;

        var tenantText = principal.FindFirst("tid")?.Value;
        var objectText = principal.FindFirst("oid")?.Value;
        if (!Guid.TryParse(tenantText, out var tenantId) || tenantId == Guid.Empty ||
            !Guid.TryParse(objectText, out var objectId) || objectId == Guid.Empty)
        {
            return null;
        }

        var tenant = tenantId.ToString("D");
        var objectValue = objectId.ToString("D");
        var identity = await _dbContext.UserExternalIdentities
            .Include(value => value.User)
            .SingleOrDefaultAsync(value =>
                value.ProviderType == IdentityProviderType.MicrosoftEntra &&
                value.Issuer == issuer &&
                value.ExternalTenantId == tenant &&
                value.ExternalObjectId == objectValue,
                cancellationToken);

        if (identity is null || !identity.User.IsActive ||
            !ProvisionedEntraIdentitySubject.IsExpected(identity.Subject, tenantId, objectId))
        {
            return null;
        }

        identity.Subject = subject;
        identity.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return identity.User;
        }
        catch (DbUpdateException)
        {
            // A concurrent first sign-in may have won the unique subject binding.
            // Re-read the exact signed subject and only accept the same canonical user.
            _dbContext.ChangeTracker.Clear();
            var raced = await _externalIdentityResolver.ResolveUserAsync(
                IdentityProviderType.MicrosoftEntra,
                issuer,
                subject,
                cancellationToken);
            return raced?.Id == identity.UserId ? raced : null;
        }
    }
}
