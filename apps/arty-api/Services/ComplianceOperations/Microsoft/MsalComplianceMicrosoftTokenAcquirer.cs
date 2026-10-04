using Microsoft.Identity.Client;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed record ComplianceMicrosoftAcquiredToken(string AccessToken, DateTimeOffset ExpiresOn);

/// <summary>Token acquisition only. The caller owns live authority, credential resolution and token validation.</summary>
public interface IComplianceMicrosoftTokenAcquirer
{
    Task<ComplianceMicrosoftAcquiredToken> AcquireAsync(
        ComplianceMicrosoftResolvedConnection connection, string clientSecret,
        CancellationToken cancellationToken = default);
}

public sealed class MsalComplianceMicrosoftTokenAcquirer : IComplianceMicrosoftTokenAcquirer
{
    public async Task<ComplianceMicrosoftAcquiredToken> AcquireAsync(
        ComplianceMicrosoftResolvedConnection connection, string clientSecret,
        CancellationToken cancellationToken = default)
    {
        var authority = $"{connection.AuthorityRoot.AbsoluteUri.TrimEnd('/')}/{connection.DirectoryTenantId:D}";
        var application = ConfidentialClientApplicationBuilder.Create(connection.ClientId.ToString("D"))
            .WithClientSecret(clientSecret).WithAuthority(authority).Build();
        var scope = $"{connection.GraphRoot.AbsoluteUri.TrimEnd('/')}/.default";
        var result = await application.AcquireTokenForClient([scope]).ExecuteAsync(cancellationToken);
        return new(result.AccessToken, result.ExpiresOn);
    }
}