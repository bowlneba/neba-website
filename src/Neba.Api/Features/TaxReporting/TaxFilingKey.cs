using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A form and year: what the filing lock covers.</summary>
internal sealed record TaxFilingKey(TaxForm Form, int TaxYear);
