using Neba.Api.Features.AddressLookups.LookUpAddress;

namespace Neba.TestFactory.AddressLookups;

internal static class AddressLookupDtoFactory
{
    public static AddressLookupDto Create(IReadOnlyCollection<AddressLookupMatchDto>? matches = null)
        => new() { Matches = matches ?? [AddressLookupMatchDtoFactory.Create()] };

    internal static IReadOnlyCollection<AddressLookupDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => Create(AddressLookupMatchDtoFactory.Bogus(faker.Random.Int(1, 3), faker)))];
    }

    public static IReadOnlyCollection<AddressLookupDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}