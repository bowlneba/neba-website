using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SkippedResultDefinitionFactory
{
    // Clear of BowlerFactory.ValidSoftwareLegacyId (100_001) so a default skip never maps to a default bowler.
    public const int ValidLegacyBowlerId = 200_001;
    public static readonly SkippedResultReason ValidReason = SkippedResultReason.UnmappedBowler;
    public const int ValidRowCount = 1;
    public const decimal ValidSoftwarePrizeMoney = 250m;
    public const string ValidRejectedErrorCode = "TournamentResult.Points.Invalid";

    private static readonly string[] RejectedErrorCodes =
        ["TournamentResult.Place.Invalid", "TournamentResult.PrizeMoney.Invalid", ValidRejectedErrorCode];

    // Default: an unmapped bowler (BowlerId null). A Rejected row gets an error code unless one is passed: the domain
    // requires it for Rejected and refuses it for every other reason.
    public static SkippedResultDefinition Create(
        int? legacyBowlerId = null,
        BowlerId? bowlerId = null,
        SkippedResultReason? reason = null,
        int? rowCount = null,
        decimal? softwarePrizeMoney = null,
        string? errorCode = null)
    {
        var resolvedReason = reason ?? ValidReason;

        return new()
        {
            LegacyBowlerId = legacyBowlerId ?? ValidLegacyBowlerId,
            BowlerId = bowlerId,
            Reason = resolvedReason,
            RowCount = rowCount ?? ValidRowCount,
            SoftwarePrizeMoney = softwarePrizeMoney ?? ValidSoftwarePrizeMoney,
            ErrorCode = errorCode ?? (resolvedReason == SkippedResultReason.Rejected ? ValidRejectedErrorCode : null)
        };
    }

    // Correlation: distinct legacy ids (the key, all > 0); BowlerId null only for UnmappedBowler;
    // RowCount >= 2 only for DuplicateRows; ErrorCode only for Rejected.
    internal static IReadOnlyCollection<SkippedResultDefinition> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var legacyBowlerIds = UniquePool.Create(Enumerable.Range(200_000, count * 4), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var reason = faker.PickRandom(SkippedResultReason.List.ToArray());

            return Create(
                legacyBowlerId: legacyBowlerIds.GetNext(),
                bowlerId: reason == SkippedResultReason.UnmappedBowler ? null : new BowlerId(Ulid.BogusString(faker)),
                reason: reason,
                rowCount: reason == SkippedResultReason.DuplicateRows ? faker.Random.Int(2, 3) : 1,
                softwarePrizeMoney: Math.Round(faker.Random.Decimal(0, 2_000), 2),
                errorCode: reason == SkippedResultReason.Rejected ? faker.PickRandom(RejectedErrorCodes) : null);
        })];
    }

    public static IReadOnlyCollection<SkippedResultDefinition> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
