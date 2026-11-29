using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

internal static class AdvancerDtoFactory
{
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W3A1";
    public const string ValidBowlerName = "Dave Smith";

    /// <summary>A bowler who advanced, with no place, block total or payout.</summary>
    public static AdvancerDto Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        int? place = null,
        int? blockTotal = null,
        bool advanced = true,
        int? alreadyAdvancedFromOrder = null,
        int? position = null,
        bool? bowled = null,
        bool? isFinalist = null,
        decimal? amount = null)
        => new(bowlerId ?? new BowlerId(ValidBowlerId), bowlerName ?? ValidBowlerName, place, blockTotal, advanced, alreadyAdvancedFromOrder)
        {
            Position = position,
            Bowled = bowled,
            IsFinalist = isFinalist,
            Amount = amount,
        };

    public static IReadOnlyList<AdvancerDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(new BowlerId(Ulid.BogusString(faker)), faker.Name.FullName(), place: index))];
    }
}