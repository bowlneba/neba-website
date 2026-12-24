using Neba.Api.Features.Tournaments.ListRegistrations;

namespace Neba.TestFactory.Tournaments;

internal static class SquadRegistrationsDtoFactory
{
    public const bool ValidAllPairsKnown = true;

    internal static SquadRegistrationsDto Create(
        IReadOnlyCollection<RegistrationDto>? registrations = null,
        IReadOnlyCollection<LanePairDto>? lanePairs = null,
        bool? allPairsKnown = null)
        => new()
        {
            Registrations = registrations ?? [RegistrationDtoFactory.Create()],
            LanePairs = lanePairs ?? [LanePairDtoFactory.Create(firstLane: 11)],
            AllPairsKnown = allPairsKnown ?? ValidAllPairsKnown
        };

    internal static IReadOnlyCollection<SquadRegistrationsDto> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            registrations: RegistrationDtoFactory.Bogus(3, seed + i),
            lanePairs: LanePairDtoFactory.Bogus(3, seed + i)))];
}
