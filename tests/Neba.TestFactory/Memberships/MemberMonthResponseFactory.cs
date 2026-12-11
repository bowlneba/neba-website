using Neba.Api.Contracts.Memberships.GetMemberCounts;

namespace Neba.TestFactory.Memberships;

public static class MemberMonthResponseFactory
{
    public static readonly DateOnly ValidMonthEnd = new(2026, 1, 31);
    public const int ValidCount = 640;
    public const int ValidPriorCount = 612;

    public static MemberMonthResponse Create(DateOnly? monthEnd = null, int? count = null, int? priorCount = null)
        => new()
        {
            MonthEnd = monthEnd ?? ValidMonthEnd,
            Count = count ?? ValidCount,
            PriorCount = priorCount ?? ValidPriorCount
        };

    // Correlation: consecutive month ends from November 2025; the running counts only grow.
    internal static IReadOnlyCollection<MemberMonthResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            monthEnd: new DateOnly(2025, 11, 1).AddMonths(i + 1).AddDays(-1),
            count: (i * 90) + faker.Random.Int(0, 89),
            priorCount: (i * 85) + faker.Random.Int(0, 84)))];
    }

    public static IReadOnlyCollection<MemberMonthResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
