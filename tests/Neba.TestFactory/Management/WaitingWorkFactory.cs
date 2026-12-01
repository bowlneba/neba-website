using Bogus;

using Neba.Website.Server.Management;

namespace Neba.TestFactory.Management;

internal static class WaitingWorkFactory
{
    public const int ValidCount = 12;
    public const string ValidSingular = "address needs verification";
    public const string ValidPlural = "addresses need verification";
    public const string ValidHref = "/management/addresses?status=unverified";

    public static WaitingWork Create(int? count = null, string? singular = null, string? plural = null, string? href = null)
        => new(count ?? ValidCount, singular ?? ValidSingular, plural ?? ValidPlural, href ?? ValidHref);

    public static IReadOnlyCollection<WaitingWork> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<WaitingWork>()
            .CustomInstantiator(f => Create(
                count: f.Random.Int(1, 99),
                singular: $"{f.Lorem.Word()} is waiting",
                plural: $"{f.Lorem.Word()} are waiting",
                href: $"/management/{f.Lorem.Slug()}"));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}