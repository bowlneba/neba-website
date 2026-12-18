using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxPay;

/// <summary>Asks for a year's pay amounts and whether pay is complete. Not cached.</summary>
internal sealed record GetTaxPayQuery : IQuery<TaxPayDto>
{
    public required int Year { get; init; }
}
