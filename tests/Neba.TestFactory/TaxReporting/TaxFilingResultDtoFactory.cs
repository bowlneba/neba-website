using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxFiling;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxFilingResultDtoFactory
{
    public const string ValidReturnId = "01000000000000000000000006";
    public const string ValidBowlerId = "01000000000000000000000001";

    public static TaxFilingResultDto Create(
        TaxReturnId? id = null,
        BowlerId? bowlerId = null,
        string bowlerName = "Smith, Pat",
        string status = "prepared",
        string? errorCode = null,
        string? errorField = null)
        => new(
            id ?? new TaxReturnId(ValidReturnId),
            bowlerId ?? new BowlerId(ValidBowlerId),
            bowlerName, status, errorCode, errorField);

    public static IReadOnlyCollection<TaxFilingResultDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<TaxFilingResultDto>()
            .CustomInstantiator(f => Create(
                TaxReturnId.New(), BowlerId.New(), $"{f.Name.LastName()}, {f.Name.FirstName()}"));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
