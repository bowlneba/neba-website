using FastEndpoints;

namespace Neba.Api.Features.Memberships.GetMemberCounts;

internal sealed class GetMemberCountsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    /// <summary>The codes of the yearly types to leave out.</summary>
    [BindFrom("excludeType")]
    public string[] ExcludeType { get; set; } = [];
}
