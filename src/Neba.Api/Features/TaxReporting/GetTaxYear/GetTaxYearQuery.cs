using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxYear;

/// <summary>Asks for a year's threshold, counts and total earnings. Not cached.</summary>
internal sealed record GetTaxYearQuery : IQuery<TaxYearDetailDto>
{
    public required int Year { get; init; }
}
