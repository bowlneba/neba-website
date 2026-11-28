using Neba.Api.Contracts.Series.GetSeriesAdvancement;

namespace Neba.TestFactory.Series;

public static class PointsListOverrideResponseFactory
{
    public const string ValidOverrideId = "01JBQ5Y7K3M9N2P4R6T8V0W6E1";
    public const string ValidBowlerId = "01JBQ5Y7K3M9N2P4R6T8V0W2A2";
    public const string ValidBowlerName = "Pat Point";
    public const string ValidReason = "From the printed point list.";
    public static readonly DateTimeOffset ValidCreatedAt = new(2025, 7, 1, 12, 0, 0, TimeSpan.Zero);

    public static PointsListOverrideResponse Create(
        string? overrideId = null, string? bowlerId = null, string? kind = null, int? points = null)
        => new()
        {
            OverrideId = overrideId ?? ValidOverrideId,
            BowlerId = bowlerId ?? ValidBowlerId,
            BowlerName = ValidBowlerName,
            Kind = kind ?? "Add",
            Points = points ?? 412,
            Reason = ValidReason,
            CreatedBy = "admin-1",
            CreatedAt = ValidCreatedAt,
            Applied = true,
        };

    public static IReadOnlyList<PointsListOverrideResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(Ulid.BogusString(faker), Ulid.BogusString(faker)))];
    }
}
