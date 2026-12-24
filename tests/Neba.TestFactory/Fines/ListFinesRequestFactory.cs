using Bogus;

using Neba.Api.Features.Fines.ListFines;

namespace Neba.TestFactory.Fines;

internal static class ListFinesRequestFactory
{
    public const int ValidYear = 2027;

    public static ListFinesRequest Create(
        int? year = null,
        string? status = null,
        int? page = null,
        int? pageSize = null)
        => new()
        {
            Year = year ?? ValidYear,
            Status = status,
            Page = page ?? 1,
            PageSize = pageSize ?? 25
        };

    public static IReadOnlyCollection<ListFinesRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            year: faker.Random.Int(2000, 2100),
            page: faker.Random.Int(1, 5),
            pageSize: faker.Random.Int(1, 100)))];
    }
}
