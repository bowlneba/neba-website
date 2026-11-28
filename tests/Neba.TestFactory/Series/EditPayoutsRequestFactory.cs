using Neba.Api.Contracts.Series.EditPayouts;

namespace Neba.TestFactory.Series;

public static class EditPayoutsRequestFactory
{
    public static EditPayoutsRequest Create(
        string? id = null,
        EditPayoutsInput? payouts = null)
        => new()
        {
            Id = id ?? Ulid.NewUlid().ToString(),
            Payouts = payouts ?? EditPayoutsInputFactory.Create(),
        };

    internal static IReadOnlyCollection<EditPayoutsRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            Ulid.BogusString(faker),
            EditPayoutsInputFactory.Bogus(1, faker).Single()))];
    }

    public static IReadOnlyCollection<EditPayoutsRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
