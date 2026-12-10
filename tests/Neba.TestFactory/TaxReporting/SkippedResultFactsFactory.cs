using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Tournaments;

namespace Neba.TestFactory.TaxReporting;

internal static class SkippedResultFactsFactory
{
    public const string ValidTournamentName = TournamentFactory.ValidName;
    public const int ValidLegacyBowlerId = SkippedResultDefinitionFactory.ValidLegacyBowlerId;
    public static readonly SkippedResultReason ValidReason = SkippedResultReason.UnmappedBowler;
    public const int ValidRowCount = 1;
    public const decimal ValidSoftwarePrizeMoney = 250m;

    // Default: an unmapped bowler, so Bowler stays null.
    public static SkippedResultFacts Create(
        TournamentId? tournamentId = null,
        string? tournamentName = null,
        int? legacyBowlerId = null,
        LinkedBowler? bowler = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        decimal? softwarePrizeMoney = null)
        => new(
            tournamentId ?? TournamentId.New(),
            tournamentName ?? ValidTournamentName,
            legacyBowlerId ?? ValidLegacyBowlerId,
            bowler,
            reason ?? ValidReason,
            rowCount ?? ValidRowCount,
            softwarePrizeMoney ?? ValidSoftwarePrizeMoney);

    // Correlation: one tournament per call's rows; distinct legacy ids; Bowler only when mapped; RowCount >= 2 only for duplicates.
    internal static IReadOnlyCollection<SkippedResultFacts> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var tournamentId = new TournamentId(Ulid.BogusString(faker));
        var tournamentName = faker.Random.Words(2);
        var legacyIds = UniquePool.Create(Enumerable.Range(200_000, count * 4), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var reason = faker.PickRandom(SkippedResultReason.List.ToArray());

            return Create(
                tournamentId: tournamentId,
                tournamentName: tournamentName,
                legacyBowlerId: legacyIds.GetNext(),
                bowler: reason == SkippedResultReason.UnmappedBowler ? null : LinkedBowlerFactory.Bogus(1, faker).Single(),
                reason: reason,
                rowCount: reason == SkippedResultReason.DuplicateRows ? faker.Random.Int(2, 3) : 1,
                softwarePrizeMoney: Math.Round(faker.Random.Decimal(0, 2_000), 2));
        })];
    }

    public static IReadOnlyCollection<SkippedResultFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
