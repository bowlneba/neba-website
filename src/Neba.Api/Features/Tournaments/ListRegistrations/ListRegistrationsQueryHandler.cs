using System.Drawing;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.ServiceDefaults.Time;

namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed class ListRegistrationsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListRegistrationsQuery, ErrorOr<SquadRegistrationsDto>>
{
    public async Task<ErrorOr<SquadRegistrationsDto>> HandleAsync(
        ListRegistrationsQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.TournamentId)
            .Select(tournament => new
            {
                tournament.TournamentType,
                tournament.BowlingCenterId,
                Squads = tournament.Squads
                    .Select(squad => new { squad.Id, squad.BowlingDateTimeUtc })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(query.TournamentId);
        }

        var squad = tournament.Squads.Find(squad => squad.Id == query.SquadId);

        if (squad is null)
        {
            return TournamentErrors.SquadNotFound(query.SquadId);
        }

        var earlierSquadIds = tournament.Squads
            .Where(other => other.BowlingDateTimeUtc < squad.BowlingDateTimeUtc)
            .Select(other => other.Id)
            .ToList();

        // No Take: these are one squad's entries, and a cap would hide bowlers from staff.
        var rows = await appDbContext.Registrations
            .AsNoTracking()
            .Where(registration => registration.SquadId == query.SquadId)
            .Select(registration => new
            {
                registration.Id,
                registration.BowlerId,
                registration.Bowler.Name,
                registration.Bowler.Gender,
                registration.Bowler.DateOfBirth,
                registration.Status,
                LaneNumber = registration.LaneAssignment != null ? (int?)registration.LaneAssignment.LaneNumber : null,
                SpotLetter = registration.LaneAssignment != null ? registration.LaneAssignment.SpotLetter : null,
                BoughtMembership = registration.BowlerMembershipId != null,
                // Paid both times. An earlier reservation nobody paid is a no-show, not an entry.
                IsReentry = registration.Status == RegistrationStatus.Paid
                    && appDbContext.Registrations.Any(earlier =>
                        earlier.BowlerId == registration.BowlerId
                        && earlier.Status == RegistrationStatus.Paid
                        && earlierSquadIds.Contains(earlier.SquadId)),
                HallOfFame = appDbContext.HallOfFameInductions.Any(induction => induction.BowlerId == registration.BowlerId)
            })
            .ToListAsync(cancellationToken);

        var sideCuts = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == query.TournamentId)
            .SelectMany(t => t.SideCuts)
            .Include(s => s.SideCut.CriteriaGroups).ThenInclude(g => g.Criteria)
            .ToListAsync(cancellationToken);

        // Ages count on the day the squad bowls.
        var squadDate = NebaTime.DateOf(squad.BowlingDateTimeUtc);

        var laneRanges = await ListLaneRangesAsync(tournament.BowlingCenterId, cancellationToken);

        int? lanesInCenter = laneRanges.Count == 0 ? null : laneRanges.Sum(range => range.PairCount * 2);
        var maxBowlers = LanePairCapacity.For(tournament.TournamentType.TeamSize, lanesInCenter);

        return new SquadRegistrationsDto
        {
            Registrations =
            [
                // Sorted here, not in SQL, so the order does not depend on the database collation.
                .. rows
                    .OrderBy(row => row.LaneNumber is null)
                    .ThenBy(row => row.LaneNumber)
                    .ThenBy(row => row.SpotLetter?.Length)
                    .ThenBy(row => row.SpotLetter, StringComparer.Ordinal)
                    .ThenBy(row => row.Name.LastName, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(row => row.Name.FirstName, StringComparer.OrdinalIgnoreCase)
                    .Select(row =>
                    {
                        var placement = SideCutPlacement.Place(sideCuts, row.Gender, row.DateOfBirth, squadDate);

                        return new RegistrationDto
                        {
                            Id = row.Id,
                            BowlerId = row.BowlerId,
                            BowlerName = row.Name.ToDisplayName(),
                            Status = row.Status.Name,
                            LaneNumber = row.LaneNumber,
                            SpotLetter = row.SpotLetter,
                            BoughtMembership = row.BoughtMembership,
                            IsReentry = row.IsReentry,
                            HallOfFame = row.HallOfFame,
                            SideCutId = placement.SideCutId,
                            SideCutUnknown = placement.Unknown
                        };
                    })
            ],
            LanePairs =
            [
                // A bowler can be on a pair the stored ranges leave out. That pair must still show.
                .. laneRanges
                    .SelectMany(range => range.LanePairs())
                    .Select(pair => pair.OddLane)
                    .Union(rows.Where(row => row.LaneNumber is not null).Select(row => FirstLaneOf(row.LaneNumber!.Value)))
                    .Order()
                    .Select(firstLane => new LanePairDto { FirstLane = firstLane, MaxBowlers = maxBowlers })
            ],
            AllPairsKnown = laneRanges.Count > 0,
            SideCuts =
            [
                .. sideCuts
                    .OrderBy(s => s.Priority)
                    .ThenBy(s => s.SideCut.DisplayOrder)
                    .Select(s => new SquadSideCutDto
                    {
                        SideCutId = s.SideCutId,
                        Name = s.SideCut.Name,
                        Color = ColorTranslator.ToHtml(s.SideCut.Indicator),
                        Priority = s.Priority,
                        Ratio = s.Ratio,
                        DisplayOrder = s.SideCut.DisplayOrder
                    })
            ]
        };
    }

    private async Task<IReadOnlyCollection<LaneRange>> ListLaneRangesAsync(
        CertificationNumber? bowlingCenterId, CancellationToken cancellationToken)
        => bowlingCenterId is null
            ? []
            : await appDbContext.BowlingCenters
                // A past tournament's center may have closed since.
                .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
                .AsNoTracking()
                .Where(center => center.CertificationNumber == bowlingCenterId)
                .SelectMany(center => center.Lanes.Ranges)
                .ToListAsync(cancellationToken);

    private static int FirstLaneOf(int lane)
        => lane % 2 == 0 ? lane - 1 : lane;
}