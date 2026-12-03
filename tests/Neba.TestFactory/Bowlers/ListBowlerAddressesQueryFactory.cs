using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;

namespace Neba.TestFactory.Bowlers;

internal static class ListBowlerAddressesQueryFactory
{
    public const int ValidPage = 1;
    public const int ValidPageSize = 25;

    public static ListBowlerAddressesQuery Create(
        BowlerAddressFilter? filter = null,
        string? search = null,
        int? page = null,
        int? pageSize = null)
        => new()
        {
            Filter = filter ?? BowlerAddressFilter.Unverified,
            Search = search,
            Page = page ?? ValidPage,
            PageSize = pageSize ?? ValidPageSize
        };
}
