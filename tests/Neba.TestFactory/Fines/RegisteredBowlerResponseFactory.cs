using Bogus;

using Neba.Api.Contracts.Fines.ListRegisteredBowlers;

namespace Neba.TestFactory.Fines;

public static class RegisteredBowlerResponseFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public const string ValidUsbcId = "1234-5678";

    public static RegisteredBowlerResponse Create(
        string? bowlerId = null,
        string? bowlerName = null,
        string? usbcId = null)
        => new()
        {
            BowlerId = bowlerId ?? ValidId,
            BowlerName = bowlerName ?? "Pell, Marcus",
            UsbcId = usbcId ?? ValidUsbcId
        };

    public static IReadOnlyCollection<RegisteredBowlerResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            bowlerId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            usbcId: faker.Random.Replace("####-####")))];
    }
}
