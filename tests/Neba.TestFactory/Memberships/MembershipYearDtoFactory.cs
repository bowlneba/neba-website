using Neba.Api.Features.Memberships.ListMembershipYears;

namespace Neba.TestFactory.Memberships;

internal static class MembershipYearDtoFactory
{
    public const int ValidYear = 2026;
    public const bool ValidIsCurrent = true;
    public const bool ValidHasSeasonStatistics = true;

    public static MembershipYearDto Create(int? year = null, bool? isCurrent = null, bool? hasSeasonStatistics = null)
        => new()
        {
            Year = year ?? ValidYear,
            IsCurrent = isCurrent ?? ValidIsCurrent,
            HasSeasonStatistics = hasSeasonStatistics ?? ValidHasSeasonStatistics
        };

    // Correlation: consecutive distinct years ending at 2026, newest first; only the newest is current.
    internal static IReadOnlyCollection<MembershipYearDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            year: ValidYear - i,
            isCurrent: i == 0,
            hasSeasonStatistics: faker.Random.Bool()))];
    }

    public static IReadOnlyCollection<MembershipYearDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
