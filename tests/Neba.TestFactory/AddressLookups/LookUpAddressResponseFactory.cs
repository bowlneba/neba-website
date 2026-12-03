using Neba.Api.Contracts.AddressLookups.LookUpAddress;

namespace Neba.TestFactory.AddressLookups;

public static class LookUpAddressResponseFactory
{
    public const bool ValidIsAvailable = true;

    public static LookUpAddressResponse Create(
        bool? isAvailable = null,
        string? unit = null,
        IReadOnlyCollection<AddressMatchResponse>? matches = null)
        => new()
        {
            IsAvailable = isAvailable ?? ValidIsAvailable,
            Unit = unit,
            Matches = matches ?? ((isAvailable ?? ValidIsAvailable) ? [AddressMatchResponseFactory.Create()] : [])
        };

    internal static IReadOnlyCollection<LookUpAddressResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => Create(matches: AddressMatchResponseFactory.Bogus(faker.Random.Int(1, 3), faker)))];
    }

    public static IReadOnlyCollection<LookUpAddressResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}