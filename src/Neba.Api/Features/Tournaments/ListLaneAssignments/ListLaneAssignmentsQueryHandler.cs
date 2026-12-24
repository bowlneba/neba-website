using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListLaneAssignmentsQuery, ErrorOr<LaneAssignmentsDto>>
{
    public async Task<ErrorOr<LaneAssignmentsDto>> HandleAsync(
        ListLaneAssignmentsQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.Id)
            .Select(tournament => new
            {
                tournament.Status,
                Squads = tournament.Squads
                    .Select(squad => new { squad.Id, squad.BowlingDateTimeUtc })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(query.Id);
        }

        // Every other status is an end: Completed, Truncated or Cancelled.
        if (tournament.Status != TournamentStatus.Scheduled)
        {
            return new LaneAssignmentsDto { HasEnded = true, Squads = [] };
        }

        var squadIds = tournament.Squads.Select(squad => squad.Id).ToList();

        // Reserved bowlers are listed like paid ones. The answer must not say, or hint, who has not paid.
        var rows = await appDbContext.Registrations
            .AsNoTracking()
            .Where(registration => squadIds.Contains(registration.SquadId) && registration.LaneAssignment != null)
            .Select(registration => new
            {
                registration.SquadId,
                registration.LaneAssignment!.LaneNumber,
                registration.LaneAssignment.SpotLetter,
                registration.Bowler.Name
            })
            .ToListAsync(cancellationToken);

        var bySquad = rows.ToLookup(row => row.SquadId);

        return new LaneAssignmentsDto
        {
            HasEnded = false,
            Squads =
            [
                .. tournament.Squads
                    .OrderBy(squad => squad.BowlingDateTimeUtc)
                    .Select(squad => new SquadLaneAssignmentsDto
                    {
                        SquadId = squad.Id,
                        StartsAt = TimeZoneInfo.ConvertTime(squad.BowlingDateTimeUtc, EasternTimeZone.Instance),
                        Bowlers =
                        [
                            // Sorted here, not in SQL, so the order does not depend on the database collation.
                            .. bySquad[squad.Id]
                                .OrderBy(row => row.LaneNumber)
                                .ThenBy(row => row.SpotLetter.Length)
                                .ThenBy(row => row.SpotLetter, StringComparer.Ordinal)
                                .ThenBy(row => row.Name.LastName, StringComparer.OrdinalIgnoreCase)
                                .ThenBy(row => row.Name.FirstName, StringComparer.OrdinalIgnoreCase)
                                .Select(row => new LaneAssignmentDto
                                {
                                    LaneNumber = row.LaneNumber,
                                    SpotLetter = row.SpotLetter,
                                    BowlerName = row.Name.ToDisplayName()
                                })
                        ]
                    })
            ]
        };
    }
}
