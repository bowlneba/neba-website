using Neba.Api.Contacts.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.TaxReporting;

internal static class RecipientAddressFactory
{
    public static RecipientAddress Create(Address? address = null)
        => RecipientAddress.Create(address ?? AddressFactory.CreateUsAddress()).Value;

    public static IReadOnlyCollection<RecipientAddress> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            AddressFactory.CreateUsAddress(street: $"{faker.Random.Int(1, 999)} Main St")))];
    }
}
