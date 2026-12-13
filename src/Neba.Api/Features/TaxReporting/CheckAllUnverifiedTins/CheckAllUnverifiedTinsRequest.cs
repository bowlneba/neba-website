using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;

internal sealed class CheckAllUnverifiedTinsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }
}
