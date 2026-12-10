using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

/// <summary>Asks for a year's earner counts, numbers only, for the portal Home. Not cached.</summary>
internal sealed record GetYearlyEarningsCountsQuery : IQuery<YearlyEarningsCountsDto>
{
    public required int Year { get; init; }
}
