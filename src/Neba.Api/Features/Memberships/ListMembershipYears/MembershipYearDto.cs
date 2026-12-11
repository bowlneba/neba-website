namespace Neba.Api.Features.Memberships.ListMembershipYears;

internal sealed record MembershipYearDto
{
    public required int Year { get; init; }

    public required bool IsCurrent { get; init; }

    public required bool HasSeasonStatistics { get; init; }
}
