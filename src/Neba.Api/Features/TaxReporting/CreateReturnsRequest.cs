using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal sealed record CreateReturnsRequest(TaxForm Form, int TaxYear, IReadOnlyList<NewReturn> Returns)
{
    public const int MaxReturns = 250;
}
