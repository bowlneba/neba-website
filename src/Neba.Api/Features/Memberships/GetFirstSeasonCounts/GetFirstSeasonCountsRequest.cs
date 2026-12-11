using FastEndpoints;

namespace Neba.Api.Features.Memberships.GetFirstSeasonCounts;

internal sealed class GetFirstSeasonCountsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }
}
