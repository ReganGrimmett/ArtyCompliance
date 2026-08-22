namespace Arty.Api.Services.Integrations.SharePoint;

public interface ISharePointAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(
        SharePointTokenRequest request,
        CancellationToken cancellationToken = default);
}