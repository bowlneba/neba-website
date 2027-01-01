using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundFactory
{
    /// <summary>With no arguments: under 18, $100 from NEBA and one place paying it.</summary>
    internal static SidePrizeFund Create(
        TournamentId? tournamentId = null,
        string? name = null,
        int? minimumAge = null,
        int? maximumAge = null,
        Gender? gender = null,
        decimal? nebaMoney = null,
        IReadOnlyCollection<SidePrizeFundContributionDefinition>? contributions = null,
        IReadOnlyCollection<SidePrizeFundPlaceDefinition>? places = null)
    {
        var created = SidePrizeFund.Create(
            tournamentId ?? TournamentId.New(),
            TournamentType.Singles,
            SidePrizeFundDefinitionFactory.Create(name, minimumAge, maximumAge, gender, nebaMoney, contributions, places));

        return created.IsError
            ? throw new InvalidOperationException($"Failed to create side prize fund: {created.Errors[0].Description}")
            : created.Value;
    }

    internal static IReadOnlyCollection<SidePrizeFund> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<SidePrizeFund>()
            .CustomInstantiator(f => Create(name: $"{f.Commerce.Department()} Fund {f.IndexFaker}"));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
