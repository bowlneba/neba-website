using Bogus;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SquadStandingsDtoFactory
{
    public static readonly DateTimeOffset ValidStartsAt = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    // The default row advances, so one row is above the line.
    private static int? RowsAbove(IReadOnlyCollection<SquadScoreRowDto>? finished)
    {
        if (finished is null)
        {
            return 1;
        }

        var last = finished.ToList().FindLastIndex(row => row.Advances);
        return last < 0 ? null : last + 1;
    }

    internal static SquadStandingsDto Create(
        SquadId? squadId = null,
        DateTimeOffset? startsAt = null,
        int? gamesPerSquad = null,
        int? entries = null,
        int? spots = null,
        int? advancing = null,
        int? cutScore = null,
        bool isPartlyImported = false,
        int? rowsAboveCut = null,
        IReadOnlyCollection<SquadScoreRowDto>? finished = null,
        IReadOnlyCollection<SquadScoreRowDto>? didNotFinish = null)
        => new()
        {
            SquadId = squadId ?? SquadId.New(),
            StartsAt = startsAt ?? ValidStartsAt,
            GamesPerSquad = gamesPerSquad ?? 5,
            Entries = entries ?? 8,
            Spots = spots ?? 1,
            Advancing = advancing ?? 1,
            CutScore = cutScore ?? 1000,
            Finished = finished ?? [SquadScoreRowDtoFactory.Create(advances: true)],
            DidNotFinish = didNotFinish ?? [],
            IsPartlyImported = isPartlyImported,
            RowsAboveCut = rowsAboveCut ?? RowsAbove(finished)
        };

    internal static IReadOnlyCollection<SquadStandingsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadStandingsDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            squadId: new SquadId(Ulid.BogusString(faker)),
            startsAt: ValidStartsAt.AddHours(i * 4),
            entries: faker.Random.Int(2, 90),
            finished: [.. SquadScoreRowDtoFactory.Bogus(3, faker)]))];
    }
}