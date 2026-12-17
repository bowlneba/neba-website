using Neba.Api.Features.TaxReporting.OrderMailedCopy;

namespace Neba.TestFactory.TaxReporting;

internal static class MailOrderDtoFactory
{
    public static MailOrderDto Create(bool? alreadyOrdered = null)
        => new(alreadyOrdered ?? false);

    public static IReadOnlyCollection<MailOrderDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<MailOrderDto>().CustomInstantiator(f => Create(f.Random.Bool()));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
