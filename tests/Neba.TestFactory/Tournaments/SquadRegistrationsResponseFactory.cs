using Neba.Api.Contracts.Tournaments.ListRegistrations;

namespace Neba.TestFactory.Tournaments;

public static class SquadRegistrationsResponseFactory
{
    public const bool ValidAllPairsKnown = true;

    public static SquadRegistrationsResponse Create(
        IReadOnlyCollection<RegistrationResponse>? registrations = null,
        IReadOnlyCollection<LanePairResponse>? lanePairs = null,
        bool? allPairsKnown = null)
        => new()
        {
            Registrations = registrations ?? [RegistrationResponseFactory.Create()],
            LanePairs = lanePairs ?? [LanePairResponseFactory.Create(firstLane: 11)],
            AllPairsKnown = allPairsKnown ?? ValidAllPairsKnown
        };

    public static IReadOnlyCollection<SquadRegistrationsResponse> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            registrations: RegistrationResponseFactory.Bogus(3, seed + i),
            lanePairs: LanePairResponseFactory.Bogus(3, seed + i)))];
}
