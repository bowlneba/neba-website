using FastEndpoints;

using Neba.Api.Contracts.Bowlers;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed class ListBowlerAddressesRequest
{
    [BindFrom("filter")]
    public string Filter { get; set; } = BowlerAddressFilterValues.Unverified;

    [BindFrom("search")]
    public string? Search { get; set; }

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}
