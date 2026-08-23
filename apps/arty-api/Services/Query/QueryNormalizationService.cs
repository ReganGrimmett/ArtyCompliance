using Arty.Application.Queries;

namespace Arty.Api.Services.Query;

public static class QueryNormalizationService
{
    public static PagedQueryRequest Normalize(
        PagedQueryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return request with
        {
            Page = request.NormalizedPage,
            PageSize = request.NormalizedPageSize,
            Search = string.IsNullOrWhiteSpace(request.Search)
                ? null
                : request.Search.Trim()
        };
    }
}
