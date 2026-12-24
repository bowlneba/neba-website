using Bogus;

using Neba.Api.Contracts.Fines;

namespace Neba.TestFactory.Fines;

public static class FineTemplateInputFactory
{

    public static FineTemplateInput Create(
        string? name = null,
        string? description = null,
        decimal? defaultAmount = null)
        => new()
        {
            Name = name ?? FineTemplateFactory.ValidName,
            Description = description ?? FineTemplateFactory.ValidDescription,
            DefaultAmount = defaultAmount ?? FineTemplateFactory.ValidDefaultAmount
        };

    public static IReadOnlyCollection<FineTemplateInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            name: $"Fine {number}",
            description: faker.Lorem.Sentence(),
            defaultAmount: faker.Random.Int(1, 20) * 5m))];
    }
}
