using Neba.Api.Contracts.SideCuts.ListSideCuts;

namespace Neba.TestFactory.Tournaments;

public static class ListSideCutsResponseFactory
{
    public static ListSideCutsResponse Create(
        IReadOnlyCollection<SideCutResponse>? sideCuts = null,
        IReadOnlyCollection<SideCutProfileResponse>? profiles = null)
        => new()
        {
            SideCuts = sideCuts ?? [SideCutResponseFactory.Create()],
            Profiles = profiles ?? [SideCutProfileResponseFactory.Create(minimumAge: 50)]
        };

    public static IReadOnlyCollection<ListSideCutsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new ListSideCutsResponse
        {
            SideCuts = SideCutResponseFactory.Bogus(3, faker.Random.Int()),
            Profiles = SideCutProfileResponseFactory.Bogus(3, faker.Random.Int())
        })];
    }
}
