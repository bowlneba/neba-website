using Bogus;

using Neba.Api.Contracts.Fines;

namespace Neba.TestFactory.Fines;

public static class BowlerFineInputFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public static BowlerFineInput Create(
        string? fineTemplateId = null,
        decimal? amount = null,
        string? squadId = null,
        string? note = null)
        => new()
        {
            FineTemplateId = fineTemplateId ?? ValidId,
            Amount = amount ?? FineTemplateFactory.ValidDefaultAmount,
            SquadId = squadId,
            Note = note
        };

    public static IReadOnlyCollection<BowlerFineInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            fineTemplateId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            amount: faker.Random.Int(1, 20) * 5m,
            squadId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            note: faker.Lorem.Sentence()))];
    }
}
