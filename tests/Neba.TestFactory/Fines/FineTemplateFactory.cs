using Bogus;

using Neba.Api.Features.Fines.Domain;

namespace Neba.TestFactory.Fines;

public static class FineTemplateFactory
{
    public const string ValidName = "Improper shirt";
    public const string ValidDescription = "A shirt with no name.";
    public const decimal ValidDefaultAmount = 10m;

    public static FineTemplate Create(
        string? name = null,
        string? description = null,
        decimal? defaultAmount = null,
        bool isRetired = false)
    {
        var created = FineTemplate.Create(
            name ?? ValidName,
            description ?? ValidDescription,
            defaultAmount ?? ValidDefaultAmount);

        if (created.IsError)
        {
            throw new InvalidOperationException($"Failed to create fine template: {created.FirstError.Description}");
        }

        var template = created.Value;

        if (isRetired)
        {
            _ = template.Update(template.Name, template.Description, template.DefaultAmount, isRetired: true);
        }

        return template;
    }

    public static IReadOnlyCollection<FineTemplate> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        var names = UniquePool.Create(
            Enumerable.Range(1, Math.Max(count, 1)).Select(number => $"Fine {number}"),
            seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            name: names.GetNext(),
            description: faker.Lorem.Sentence(),
            defaultAmount: faker.Random.Int(1, 20) * 5m))];
    }
}
