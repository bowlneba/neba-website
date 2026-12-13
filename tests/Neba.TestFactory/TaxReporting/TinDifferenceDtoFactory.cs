using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.ListTinDifferences;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.TaxReporting;

internal static class TinDifferenceDtoFactory
{
    public static TinDifferenceDto Create(
        BowlerId? bowlerId = null, Name? name = null, string? status = null, IReadOnlyCollection<string>? fields = null)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            Status = status ?? TinStatusValues.Verified,
            Fields = fields ?? [OwnedFieldValues.LastName]
        };

    internal static IReadOnlyCollection<TinDifferenceDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName())))];
    }

    public static IReadOnlyCollection<TinDifferenceDto> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
