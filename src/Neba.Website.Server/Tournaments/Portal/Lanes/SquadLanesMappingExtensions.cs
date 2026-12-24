using Neba.Api.Contracts.Tournaments.ListRegistrations;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

internal static class SquadLanesMappingExtensions
{
    // The name of the API's RegistrationStatus.Paid.
    private const string Paid = "Paid";

    extension(SquadRegistrationsResponse response)
    {
        public SquadLanesViewModel ToViewModel()
        {
            var bowlers = response.Registrations.Select(registration => registration.ToViewModel())
                .ToLookup(registration => registration.FirstLane);

            return new SquadLanesViewModel
            {
                Pairs = [.. response.LanePairs.Select(pair => new LanePairViewModel
                {
                    FirstLane = pair.FirstLane,
                    MaxBowlers = pair.MaxBowlers,
                    // The API sorts by lane, then letter. A box shows a pair, so sort its bowlers by letter.
                    Bowlers = [.. bowlers[pair.FirstLane]
                        .OrderBy(bowler => bowler.SpotLetter?.Length)
                        .ThenBy(bowler => bowler.SpotLetter, StringComparer.Ordinal)]
                })],
                AllPairsKnown = response.AllPairsKnown,
                NoLane = [.. bowlers[null]]
            };
        }
    }

    extension(RegistrationResponse response)
    {
        public RegistrationViewModel ToViewModel() => new()
        {
            RegistrationId = response.RegistrationId,
            BowlerName = response.BowlerName,
            IsPaid = response.Status == Paid,
            // Lanes 1 and 2 are a pair, then 3 and 4.
            FirstLane = response.LaneNumber - ((response.LaneNumber - 1) % 2),
            SpotLetter = response.SpotLetter,
            BoughtMembership = response.BoughtMembership,
            IsReentry = response.IsReentry,
            HallOfFame = response.HallOfFame
        };
    }
}
