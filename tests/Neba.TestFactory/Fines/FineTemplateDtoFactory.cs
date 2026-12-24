using Bogus;

using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.ListFineTemplates;

namespace Neba.TestFactory.Fines;

internal static class FineTemplateDtoFactory
{
    public const string ValidId = "01MAJNHX00GSTKNDXGQV1KTCZM";
    public const uint ValidVersion = 731;

    public static FineTemplateDto Create(
        FineTemplateId? id = null,
        string? name = null,
        string? description = null,
        decimal? defaultAmount = null,
        bool isRetired = false,
        bool hasBeenGiven = false,
        uint? version = null)
        => new()
        {
            Id = id ?? new FineTemplateId(ValidId),
            Name = name ?? FineTemplateFactory.ValidName,
            Description = description ?? FineTemplateFactory.ValidDescription,
            DefaultAmount = defaultAmount ?? FineTemplateFactory.ValidDefaultAmount,
            IsRetired = isRetired,
            HasBeenGiven = hasBeenGiven,
            Version = version ?? ValidVersion
        };

    public static IReadOnlyCollection<FineTemplateDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            id: new FineTemplateId(faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0")),
            name: $"Fine {number}",
            description: faker.Lorem.Sentence(),
            defaultAmount: faker.Random.Int(1, 20) * 5m,
            isRetired: faker.Random.Bool(),
            hasBeenGiven: faker.Random.Bool(),
            version: faker.Random.UInt(1, 1000)))];
    }
}
