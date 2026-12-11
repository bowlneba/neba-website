namespace Neba.Api.Features.Memberships.GetFirstSeasonCounts;

internal sealed record FirstSeasonCountsDto
{
    public required int NewMembers { get; init; }

    public int? BowledTwoOrMore { get; init; }
}
