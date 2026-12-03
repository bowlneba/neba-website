using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.BowlingCenters;

public static class BowlingCenterRecordSummaryResponseFactory
{
    public static BowlingCenterRecordSummaryResponse Create(
        string? certificationNumber = null,
        string? name = null,
        string? city = null,
        string? region = null,
        BowlingCenterStatus? status = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Name = name ?? BowlingCenterFactory.ValidName,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Status = (status ?? BowlingCenterFactory.ValidStatus).Name
        };

    internal static IReadOnlyCollection<BowlingCenterRecordSummaryResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(index => Create(
            certificationNumber: (10_000 + index).ToString(System.Globalization.CultureInfo.InvariantCulture),
            name: faker.Company.CompanyName(),
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            status: faker.PickRandom(BowlingCenterStatus.List.ToArray())))];
    }

    public static IReadOnlyCollection<BowlingCenterRecordSummaryResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
