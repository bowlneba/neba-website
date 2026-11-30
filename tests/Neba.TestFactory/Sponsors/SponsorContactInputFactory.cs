using Neba.Api.Contracts.Sponsors.CreateSponsor;

namespace Neba.TestFactory.Sponsors;

public static class SponsorContactInputFactory
{
    public const string ValidName = "Pat Jones";
    public const string ValidPhoneNumberType = "M";
    public const string ValidPhoneNumber = "8605550100";
    public const string ValidEmail = "pat@example.com";

    public static SponsorContactInput Create(
        string? name = null,
        string? phoneNumberType = null,
        string? phoneNumber = null,
        string? extension = null,
        string? email = null)
        => new()
        {
            Name = name ?? ValidName,
            PhoneNumberType = phoneNumberType ?? ValidPhoneNumberType,
            PhoneNumber = phoneNumber ?? ValidPhoneNumber,
            Extension = extension,
            Email = email ?? ValidEmail,
        };

    public static IReadOnlyCollection<SponsorContactInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<SponsorContactInput>()
            .CustomInstantiator(f => new SponsorContactInput
            {
                Name = f.Name.FullName(),
                PhoneNumberType = ValidPhoneNumberType,
                PhoneNumber = f.Random.ReplaceNumbers("860#######"),
                Email = f.Internet.Email(),
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
