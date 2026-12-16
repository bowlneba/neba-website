using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class RecipientNameFactory
{
    public const string ValidFirstName = "John";
    public const string ValidLastName = "Doe";

    public static RecipientName Create(string? firstName = null, string? lastName = null, NameSuffix? suffix = null)
        => RecipientName.Create(firstName ?? ValidFirstName, lastName ?? ValidLastName, suffix).Value;

    public static IReadOnlyCollection<RecipientName> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.String2(8), faker.Random.String2(10)))];
    }
}
