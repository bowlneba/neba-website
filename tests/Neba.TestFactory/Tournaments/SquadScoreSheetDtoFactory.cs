using Bogus;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrintSquadScores;

namespace Neba.TestFactory.Tournaments;

public static class SquadScoreSheetDtoFactory
{
    public const string ValidTournamentName = "Fall Non-Champions";
    public const string ValidBowlingCenterName = "Sample Lanes";
    public static readonly DateTimeOffset ValidPrintedAt = new(2027, 1, 9, 17, 42, 0, TimeSpan.FromHours(-5));

    /// <summary>One squad's sheet, with no tournament logo by default.</summary>
    internal static SquadScoreSheetDto Create(
        string? tournamentName = null,
        string? bowlingCenterName = null,
        byte[]? logo = null,
        DateTimeOffset? printedAt = null,
        SquadStandingsDto? standings = null,
        IReadOnlyDictionary<SquadId, DateTimeOffset>? squadStarts = null)
    {
        standings ??= SquadStandingsDtoFactory.Create();

        return new()
        {
            TournamentName = tournamentName ?? ValidTournamentName,
            BowlingCenterName = bowlingCenterName ?? ValidBowlingCenterName,
            Logo = logo,
            PrintedAt = printedAt ?? ValidPrintedAt,
            Standings = standings,
            SquadStarts = squadStarts
                ?? new Dictionary<SquadId, DateTimeOffset> { [standings.SquadId] = standings.StartsAt }
        };
    }

    internal static IReadOnlyCollection<SquadScoreSheetDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadScoreSheetDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            tournamentName: faker.Company.CompanyName(),
            standings: SquadStandingsDtoFactory.Bogus(1, faker).Single()))];
    }
}