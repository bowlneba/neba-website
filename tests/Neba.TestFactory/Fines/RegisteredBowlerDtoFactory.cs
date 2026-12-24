using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.ListRegisteredBowlers;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Fines;

internal static class RegisteredBowlerDtoFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public const string ValidUsbcId = "1234-5678";

    public static RegisteredBowlerDto Create(
        BowlerId? id = null,
        Name? name = null,
        string? usbcId = null)
        => new()
        {
            Id = id ?? new BowlerId(ValidId),
            Name = name ?? NameFactory.Create(firstName: "Marcus", lastName: "Pell"),
            UsbcId = usbcId ?? ValidUsbcId
        };

    public static IReadOnlyCollection<RegisteredBowlerDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            id: new BowlerId(faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0")),
            name: NameFactory.Create(firstName: faker.Name.FirstName(), lastName: faker.Name.LastName()),
            usbcId: faker.Random.Replace("####-####")))];
    }
}
