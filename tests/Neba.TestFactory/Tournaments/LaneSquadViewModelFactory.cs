using Bogus;

using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.TestFactory.Tournaments;

public static class LaneSquadViewModelFactory
{
    public const string ValidId = "01JX0000000000000000000002";
    public static readonly DateTimeOffset ValidStartsAt = new(2025, 10, 4, 9, 0, 0, TimeSpan.FromHours(-4));

    public static LaneSquadViewModel Create(
        string? id = null,
        DateTimeOffset? startsAt = null,
        IReadOnlyList<LaneRowViewModel>? rows = null)
        => new()
        {
            Id = id ?? ValidId,
            StartsAt = startsAt ?? ValidStartsAt,
            Rows = rows ?? [LaneRowViewModelFactory.Create()]
        };

    public static IReadOnlyList<LaneSquadViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyList<LaneSquadViewModel> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            id: Ulid.BogusString(faker),
            startsAt: ValidStartsAt.AddHours(4 * i),
            rows: LaneRowViewModelFactory.Bogus(4, faker)))];
    }
}
