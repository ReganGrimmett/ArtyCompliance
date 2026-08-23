namespace Arty.Application.Queries;

public enum SortDirection
{
    Ascending = 0,
    Descending = 1
}

public sealed record PagedQueryRequest(
    int Page = 1,
    int PageSize = 50,
    string? Search = null,
    string? SortBy = null,
    SortDirection Direction = SortDirection.Ascending)
{
    public int NormalizedPage =>
        Page < 1 ? 1 : Page;

    public int NormalizedPageSize =>
        PageSize switch
        {
            < 1 => 50,
            > 250 => 250,
            _ => PageSize
        };
}
