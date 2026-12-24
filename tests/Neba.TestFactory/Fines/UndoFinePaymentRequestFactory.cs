using Bogus;

using Neba.Api.Features.Fines.UndoFinePayment;

namespace Neba.TestFactory.Fines;

internal static class UndoFinePaymentRequestFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public const uint ValidVersion = 731;

    public static UndoFinePaymentRequest Create(
        string? fineId = null,
        uint? version = null)
        => new()
        {
            FineId = fineId ?? ValidId,
            Version = version ?? ValidVersion
        };

    public static IReadOnlyCollection<UndoFinePaymentRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            fineId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            version: faker.Random.UInt(1, 1000)))];
    }
}
