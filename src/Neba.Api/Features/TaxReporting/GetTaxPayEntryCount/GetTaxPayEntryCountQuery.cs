using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

/// <summary>Asks for a year's entry count, tournament by tournament. Not cached.</summary>
internal sealed record GetTaxPayEntryCountQuery : IQuery<TaxPayEntryCountDto>
{
    public required int Year { get; init; }
}
