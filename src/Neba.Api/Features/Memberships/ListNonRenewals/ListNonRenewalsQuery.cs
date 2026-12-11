using Neba.Api.Messaging;

namespace Neba.Api.Features.Memberships.ListNonRenewals;

/// <summary>Asks for one page of the members who have not renewed for a year. Not cached.</summary>
internal sealed record ListNonRenewalsQuery : IQuery<PagedResult<NonRenewalDto>>, IPaginationQuery
{
    public required int Year { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }
}
