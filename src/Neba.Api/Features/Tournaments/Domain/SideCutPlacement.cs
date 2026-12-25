using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Which side cut a bowler is in, if any. Unknown when their record cannot settle it.</summary>
internal readonly record struct SideCutPlacement(SideCutId? SideCutId, bool Unknown)
{
    public static SideCutPlacement Place(
        IEnumerable<TournamentSideCut> sideCuts, Gender? gender, DateOnly? dateOfBirth, DateOnly onDate)
    {
        foreach (var pool in sideCuts.GroupBy(s => s.Priority).OrderBy(pool => pool.Key))
        {
            var results = pool
                .OrderBy(s => s.SideCut.DisplayOrder)
                .Select(s => (s.SideCutId, Match: s.SideCut.Matches(gender, dateOfBirth, onDate)))
                .ToList();

            if (results.Find(r => r.Match == true) is { Match: true } found)
            {
                return new(found.SideCutId, false);
            }

            if (results.Exists(r => r.Match is null))
            {
                return new(null, true);
            }
        }

        return new(null, false);
    }
}
