using Neba.Api.Contracts;

namespace Neba.TestFactory;

public static class PaginationResponseFactory
{
    public const int ValidPageNumber = 1;
    public const int ValidPageSize = 25;

    public static PaginationResponse<T> Create<T>(
        IReadOnlyCollection<T>? items = null,
        int? totalItems = null,
        int? pageNumber = null,
        int? pageSize = null)
        => new()
        {
            Items = items ?? [],
            TotalItems = totalItems ?? items?.Count ?? 0,
            PageNumber = pageNumber ?? ValidPageNumber,
            PageSize = pageSize ?? ValidPageSize
        };
}
