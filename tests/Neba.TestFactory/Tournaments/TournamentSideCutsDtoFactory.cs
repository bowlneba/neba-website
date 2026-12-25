using Neba.Api.Features.Tournaments.GetTournamentSideCuts;

namespace Neba.TestFactory.Tournaments;

internal static class TournamentSideCutsDtoFactory
{
    public static TournamentSideCutsDto Create(
        IReadOnlyCollection<TournamentSideCutDto>? sideCuts = null)
        => new()
        {
            SideCuts = sideCuts ?? [TournamentSideCutDtoFactory.Create()]
        };

    public static IReadOnlyCollection<TournamentSideCutsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new TournamentSideCutsDto
        {
            SideCuts = TournamentSideCutDtoFactory.Bogus(3, faker.Random.Int())
        })];
    }
}
