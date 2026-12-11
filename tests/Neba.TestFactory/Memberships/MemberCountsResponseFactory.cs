using Neba.Api.Contracts.Memberships.GetMemberCounts;

namespace Neba.TestFactory.Memberships;

public static class MemberCountsResponseFactory
{
    public static readonly DateOnly ValidAsOf = new(2026, 6, 15);
    public const int ValidTotal = 987;
    public const int ValidPriorTotalAtSameDate = 952;

    public static MemberCountsResponse Create(
        DateOnly? asOf = null,
        int? total = null,
        int? priorTotalAtSameDate = null,
        IReadOnlyCollection<MemberMonthResponse>? months = null,
        IReadOnlyCollection<MemberStateResponse>? states = null)
        => new()
        {
            AsOf = asOf ?? ValidAsOf,
            Total = total ?? ValidTotal,
            PriorTotalAtSameDate = priorTotalAtSameDate ?? ValidPriorTotalAtSameDate,
            Months = months ?? [MemberMonthResponseFactory.Create()],
            States = states ?? [MemberStateResponseFactory.Create()]
        };

    internal static IReadOnlyCollection<MemberCountsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            total: faker.Random.Int(0, 1_500),
            priorTotalAtSameDate: faker.Random.Int(0, 1_500),
            months: MemberMonthResponseFactory.Bogus(14, faker),
            states: MemberStateResponseFactory.Bogus(8, faker)))];
    }

    public static IReadOnlyCollection<MemberCountsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
