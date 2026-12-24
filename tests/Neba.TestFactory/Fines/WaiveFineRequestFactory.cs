using Bogus;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.WaiveFine;

namespace Neba.TestFactory.Fines;

public static class WaiveFineRequestFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public const uint ValidVersion = 731;

    public static WaiveFineRequest Create(
        string? fineId = null,
        uint? version = null,
        string? reason = null)
        => new()
        {
            FineId = fineId ?? ValidId,
            Version = version ?? ValidVersion,
            Waiver = new FineWaiverInput { Reason = reason ?? BowlerFineFactory.ValidWaiveReason }
        };

    public static IReadOnlyCollection<WaiveFineRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            fineId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            version: faker.Random.UInt(1, 1000),
            reason: faker.Lorem.Sentence()))];
    }
}