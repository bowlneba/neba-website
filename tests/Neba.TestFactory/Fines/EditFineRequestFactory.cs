using Bogus;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.EditFine;

namespace Neba.TestFactory.Fines;

public static class EditFineRequestFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public const uint ValidVersion = 731;

    public static EditFineRequest Create(
        string? fineId = null,
        uint? version = null,
        BowlerFineInput? fine = null)
        => new()
        {
            FineId = fineId ?? ValidId,
            Version = version ?? ValidVersion,
            Fine = fine ?? BowlerFineInputFactory.Create()
        };

    public static IReadOnlyCollection<EditFineRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            fineId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            version: faker.Random.UInt(1, 1000),
            fine: BowlerFineInputFactory.Create(amount: faker.Random.Int(1, 20) * 5m)))];
    }
}
