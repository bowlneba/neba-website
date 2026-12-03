using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;

namespace Neba.TestFactory.Bowlers;

internal static class ListBowlerAddressesRequestFactory
{
    public static ListBowlerAddressesRequest Create(
        BowlerAddressFilter? filter = null,
        string? search = null,
        int? page = null,
        int? pageSize = null)
        => new()
        {
            Filter = (filter ?? BowlerAddressFilter.Unverified).Name,
            Search = search,
            Page = page ?? ListBowlerAddressesQueryFactory.ValidPage,
            PageSize = pageSize ?? ListBowlerAddressesQueryFactory.ValidPageSize
        };
}
