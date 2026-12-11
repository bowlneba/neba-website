using Neba.Api.Contracts.Memberships.ListMembershipYears;

namespace Neba.TestFactory.Memberships;

public static class MembershipYearResponseFactory
{
    public const int ValidYear = 2026;
    public const bool ValidIsCurrent = true;
    public const bool ValidHasSeasonStatistics = true;

    public static MembershipYearResponse Create(int? year = null, bool? isCurrent = null, bool? hasSeasonStatistics = null)
        => new()
        {
            Year = year ?? ValidYear,
            IsCurrent = isCurrent ?? ValidIsCurrent,
            HasSeasonStatistics = hasSeasonStatistics ?? ValidHasSeasonStatistics
        };

    // Correlation: consecutive distinct years ending at 2026, newest first; only the newest is current.
    internal static IReadOnlyCollection<MembershipYearResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            year: ValidYear - i,
            isCurrent: i == 0,
            hasSeasonStatistics: faker.Random.Bool()))];
    }

    public static IReadOnlyCollection<MembershipYearResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
