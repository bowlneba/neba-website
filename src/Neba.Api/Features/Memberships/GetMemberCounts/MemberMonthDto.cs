namespace Neba.Api.Features.Memberships.GetMemberCounts;

internal sealed record MemberMonthDto
{
    public required DateOnly MonthEnd { get; init; }

    public int? Count { get; init; }

    public int? PriorCount { get; init; }
}
