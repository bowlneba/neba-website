using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

/// <summary>Asks whether a year is ready to file. Not cached; always answers.</summary>
internal sealed record GetTaxYearReadinessQuery : IQuery<TaxYearReadinessDto>
{
    public required int Year { get; init; }
}
