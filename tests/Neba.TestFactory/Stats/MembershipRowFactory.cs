using Bogus;

using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;

namespace Neba.TestFactory.Stats;

internal static class MembershipRowFactory
{
    public static readonly MembershipType ValidType = MembershipType.Renewal;
    public static readonly DateOnly ValidEndDate = new(2026, 12, 31);

    public static MembershipRow Create(
        BowlerId? bowlerId = null,
        MembershipType? type = null,
        DateOnly? endDate = null)
        => new(
            bowlerId ?? BowlerId.New(),
            type ?? ValidType,
            endDate ?? ValidEndDate);

    public static IReadOnlyCollection<MembershipRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new MembershipRow(
                BowlerId.New(),
                faker.PickRandom(MembershipType.List.ToArray()),
                new DateOnly(2026, 12, 31)))];
    }
}
