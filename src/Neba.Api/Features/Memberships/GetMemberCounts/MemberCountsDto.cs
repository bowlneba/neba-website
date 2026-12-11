namespace Neba.Api.Features.Memberships.GetMemberCounts;

internal sealed record MemberCountsDto
{
    public required DateOnly AsOf { get; init; }

    public int? Total { get; init; }

    public int? PriorTotalAtSameDate { get; init; }

    public required IReadOnlyCollection<MemberMonthDto> Months { get; init; }

    public required IReadOnlyCollection<MemberStateDto> States { get; init; }
}
