using Bogus;

using Neba.Api.Contracts.Fines.GiveFine;

namespace Neba.TestFactory.Fines;

public static class GivenFineResponseFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public static GivenFineResponse Create(
        string? id = null)
        => new()
        {
            Id = id ?? ValidId
        };

    public static IReadOnlyCollection<GivenFineResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            id: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0")))];
    }
}
