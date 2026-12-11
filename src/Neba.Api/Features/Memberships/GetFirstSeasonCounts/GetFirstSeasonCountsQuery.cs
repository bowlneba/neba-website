using Neba.Api.Messaging;

namespace Neba.Api.Features.Memberships.GetFirstSeasonCounts;

/// <summary>Asks for a year's new member counts. Not cached.</summary>
internal sealed record GetFirstSeasonCountsQuery : IQuery<FirstSeasonCountsDto>
{
    public required int Year { get; init; }
}
