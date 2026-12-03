using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

/// <summary>Asks for one page of living bowlers for the staff address list. Not cached.</summary>
internal sealed record ListBowlerAddressesQuery
    : IQuery<PagedResult<BowlerAddressListItemDto>>, IPaginationQuery
{
    public required BowlerAddressFilter Filter { get; init; }

    public string? Search { get; init; }

    /// <inheritdoc />
    public required int Page { get; init; }

    /// <inheritdoc />
    public required int PageSize { get; init; }
}
