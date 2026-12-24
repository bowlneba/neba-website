using Bogus;

using Neba.Api.Contracts.Fines.CreateFineTemplate;

namespace Neba.TestFactory.Fines;

public static class CreatedFineTemplateResponseFactory
{
    public const string ValidId = "01MAJNHX00GSTKNDXGQV1KTCZM";

    public static CreatedFineTemplateResponse Create(
        string? id = null)
        => new()
        {
            Id = id ?? ValidId
        };

    public static IReadOnlyCollection<CreatedFineTemplateResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            id: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0")))];
    }
}
