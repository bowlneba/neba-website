using Neba.Api.Contracts.Series.SetFinaleOrder;

namespace Neba.TestFactory.Series;

public static class SetFinaleOrderRequestFactory
{
    public static SetFinaleOrderRequest Create(
        string? id = null,
        SetFinaleOrderInput? finishingOrder = null)
        => new()
        {
            Id = id ?? Ulid.NewUlid().ToString(),
            FinishingOrder = finishingOrder ?? SetFinaleOrderInputFactory.Create(),
        };

    internal static IReadOnlyCollection<SetFinaleOrderRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            Ulid.BogusString(faker),
            SetFinaleOrderInputFactory.Bogus(1, faker).Single()))];
    }

    public static IReadOnlyCollection<SetFinaleOrderRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
