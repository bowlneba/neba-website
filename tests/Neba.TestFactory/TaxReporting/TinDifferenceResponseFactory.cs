using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ListTinDifferences;

namespace Neba.TestFactory.TaxReporting;

public static class TinDifferenceResponseFactory
{
    public const string ValidBowlerId = "01JSTX1234567890ABCDEFGHJK";
    public const string ValidBowlerName = "David Smith";

    public static TinDifferenceResponse Create(
        string? bowlerId = null,
        string? bowlerName = null,
        string? status = null,
        IReadOnlyCollection<string>? fields = null)
        => new()
        {
            BowlerId = bowlerId ?? ValidBowlerId,
            BowlerName = bowlerName ?? ValidBowlerName,
            Status = status ?? TinStatusValues.Verified,
            Fields = fields ?? [OwnedFieldValues.LastName]
        };

    internal static IReadOnlyCollection<TinDifferenceResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: Ulid.BogusString(faker),
            bowlerName: faker.Name.FullName()))];
    }

    public static IReadOnlyCollection<TinDifferenceResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
