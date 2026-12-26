using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.TestFactory.Tournaments;

public static class SquadLanesViewModelFactory
{
    public const bool ValidAllPairsKnown = true;

    public static SquadLanesViewModel Create(
        IReadOnlyList<LanePairViewModel>? pairs = null,
        bool? allPairsKnown = null,
        IReadOnlyList<RegistrationViewModel>? noLane = null,
        IReadOnlyList<SquadSideCutViewModel>? sideCuts = null)
        => new()
        {
            Pairs = pairs ?? [LanePairViewModelFactory.Create()],
            AllPairsKnown = allPairsKnown ?? ValidAllPairsKnown,
            NoLane = noLane ?? [],
            SideCuts = sideCuts ?? []
        };

    public static IReadOnlyList<SquadLanesViewModel> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(pairs: LanePairViewModelFactory.Bogus(3, seed + i)))];
}