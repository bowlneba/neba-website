using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ListTaxYears;

/// <summary>Asks for the years the 1099 page lists, newest first. Not cached.</summary>
internal sealed record ListTaxYearsQuery : IQuery<IReadOnlyCollection<TaxYearDto>>;
