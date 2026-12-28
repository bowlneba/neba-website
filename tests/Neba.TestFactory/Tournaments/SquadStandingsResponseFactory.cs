using Bogus;

using Neba.Api.Contracts.Tournaments.ListSquadScores;

namespace Neba.TestFactory.Tournaments;

public static class SquadStandingsResponseFactory
{
    public const string ValidSquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y";
    public static readonly DateTimeOffset ValidStartsAt = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    // The default row advances, so one row is above the line.
    private static int? RowsAbove(IReadOnlyCollection<SquadScoreRowResponse>? finished)
    {
        if (finished is null)
        {
            return 1;
        }

        var last = finished.ToList().FindLastIndex(row => row.Advances);
        return last < 0 ? null : last + 1;
    }

    public static SquadStandingsResponse Create(
        string? squadId = null,
        DateTimeOffset? startsAt = null,
        int? gamesPerSquad = null,
        int? entries = null,
        int? spots = null,
        int? advancing = null,
        int? cutScore = null,
        bool isPartlyImported = false,
        int? rowsAboveCut = null,
        IReadOnlyCollection<SquadScoreRowResponse>? finished = null,
        IReadOnlyCollection<SquadScoreRowResponse>? didNotFinish = null,
        bool hasCut = true)
        => new()
        {
            SquadId = squadId ?? ValidSquadId,
            StartsAt = startsAt ?? ValidStartsAt,
            GamesPerSquad = gamesPerSquad ?? 5,
            Entries = entries ?? 8,
            Spots = hasCut ? spots ?? 1 : null,
            Advancing = hasCut ? advancing ?? 1 : null,
            CutScore = hasCut ? cutScore ?? 1000 : null,
            Finished = finished ?? [SquadScoreRowResponseFactory.Create(advances: true)],
            DidNotFinish = didNotFinish ?? [],
            IsPartlyImported = isPartlyImported,
            RowsAboveCut = hasCut
                ? rowsAboveCut ?? RowsAbove(finished)
                : null
        };

    public static IReadOnlyCollection<SquadStandingsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadStandingsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            squadId: Ulid.BogusString(faker),
            startsAt: ValidStartsAt.AddHours(i * 4),
            entries: faker.Random.Int(2, 90),
            finished: [.. SquadScoreRowResponseFactory.Bogus(3, faker)]))];
    }
}