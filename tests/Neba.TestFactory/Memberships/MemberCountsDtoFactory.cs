using Neba.Api.Features.Memberships.GetMemberCounts;

namespace Neba.TestFactory.Memberships;

internal static class MemberCountsDtoFactory
{
    public static readonly DateOnly ValidAsOf = new(2026, 6, 15);
    public const int ValidTotal = 987;
    public const int ValidPriorTotalAtSameDate = 952;

    public static MemberCountsDto Create(
        DateOnly? asOf = null,
        int? total = null,
        int? priorTotalAtSameDate = null,
        IReadOnlyCollection<MemberMonthDto>? months = null,
        IReadOnlyCollection<MemberStateDto>? states = null)
        => new()
        {
            AsOf = asOf ?? ValidAsOf,
            Total = total ?? ValidTotal,
            PriorTotalAtSameDate = priorTotalAtSameDate ?? ValidPriorTotalAtSameDate,
            Months = months ?? [MemberMonthDtoFactory.Create()],
            States = states ?? [MemberStateDtoFactory.Create()]
        };

    internal static IReadOnlyCollection<MemberCountsDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            total: faker.Random.Int(0, 1_500),
            priorTotalAtSameDate: faker.Random.Int(0, 1_500),
            months: MemberMonthDtoFactory.Bogus(14, faker),
            states: MemberStateDtoFactory.Bogus(8, faker)))];
    }

    public static IReadOnlyCollection<MemberCountsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
