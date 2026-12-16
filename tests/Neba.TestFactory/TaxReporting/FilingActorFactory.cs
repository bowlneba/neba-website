using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class FilingActorFactory
{
    public const string ValidId = "01JZZZZZZZZZZZZZZZZZZZZZZZ";
    public const string ValidName = "staff@example.com";
    public static readonly DateTimeOffset ValidAcceptedAt = new(2027, 1, 10, 14, 55, 0, TimeSpan.Zero);

    public static FilingActor Create(string? id = null, string? name = null, DateTimeOffset? twoFactorAcceptedAt = null)
        => new(id ?? ValidId, name ?? ValidName, twoFactorAcceptedAt ?? ValidAcceptedAt);

    public static FilingActor CreateWithoutTwoFactor()
        => new(ValidId, ValidName, null);

    public static IReadOnlyCollection<FilingActor> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(Ulid.BogusString(faker), faker.Internet.Email()))];
    }
}
