using Bogus;

using Neba.Api.Features.Fines.GetFineCounts;

namespace Neba.TestFactory.Fines;

internal static class FineCountsDtoFactory
{
    public const int ValidUnpaid = 3;

    public static FineCountsDto Create(
        int? unpaid = null)
        => new()
        {
            Unpaid = unpaid ?? ValidUnpaid
        };

    public static IReadOnlyCollection<FineCountsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            unpaid: faker.Random.Int(0, 40)))];
    }
}
