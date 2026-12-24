using Neba.Api.Contracts.Tournaments.ListLaneAssignments;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

internal static class LaneAssignmentMappingExtensions
{
    extension(LaneAssignmentsResponse response)
    {
        public LaneAssignmentsViewModel ToViewModel() => new()
        {
            HasEnded = response.HasEnded,
            Squads = [.. response.Squads.Select(squad => squad.ToViewModel())]
        };
    }

    extension(SquadLaneAssignmentsResponse response)
    {
        public LaneSquadViewModel ToViewModel() => new()
        {
            Id = response.SquadId,
            StartsAt = response.StartsAt,
            // The API sorts by lane, then letter. A row shows a pair, so sort by pair, then letter.
            Rows =
            [
                .. response.Bowlers
                    .Select(bowler => new LaneRowViewModel
                    {
                        // Lanes 1 and 2 are a pair, then 3 and 4.
                        PairStart = bowler.LaneNumber - ((bowler.LaneNumber - 1) % 2),
                        SpotLetter = bowler.SpotLetter,
                        BowlerName = bowler.BowlerName
                    })
                    .OrderBy(row => row.PairStart)
                    .ThenBy(row => row.SpotLetter.Length)
                    .ThenBy(row => row.SpotLetter, StringComparer.Ordinal)
            ]
        };
    }
}
