using System.Drawing;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.Api.Features.Tournaments;

/// <summary>A tournament's squads with their standings, for every use case that shows squad scores.</summary>
/// <param name="ShowsScores">False for a Cancelled tournament or a type that shows none.</param>
/// <param name="SquadIds">Every squad of the tournament, whether or not scores show.</param>
/// <param name="Squads">Empty when no scores show.</param>
internal sealed record SquadStandingsReading(
    bool ShowsScores,
    IReadOnlyCollection<SquadId> SquadIds,
    IReadOnlyList<SquadStandingsDto> Squads);

internal sealed class SquadStandingsReader(AppDbContext appDbContext)
{
    private const int FirstYearWithOwnSideCuts = 2026;

    public async Task<ErrorOr<SquadStandingsReading>> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.Status,
                t.TournamentType,
                t.StartDate,
                t.GamesPerSquad,
                t.SquadCutRatio,
                Squads = t.Squads.Select(s => new { s.Id, s.BowlingDateTimeUtc }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(id);
        }

        var squads = tournament.Squads.OrderBy(s => s.BowlingDateTimeUtc).ToList();
        var squadIds = squads.ConvertAll(s => s.Id);

        if (tournament.Status == TournamentStatus.Cancelled || !tournament.TournamentType.ShowsSquadScores)
        {
            return new SquadStandingsReading(false, squadIds, []);
        }

        var scores = await appDbContext.SquadScores
            .AsNoTracking()
            // Nothing stops a game number below 1 from being stored, and it has no column.
            .Where(s => squadIds.Contains(s.SquadId) && s.GameNumber > 0)
            .Select(s => new
            {
                s.SquadId,
                s.BowlerId,
                s.Bowler.Name,
                s.Bowler.Gender,
                s.Bowler.DateOfBirth,
                s.GameNumber,
                s.Score
            })
            .ToListAsync(cancellationToken);

        var paid = await appDbContext.Registrations
            .AsNoTracking()
            .Where(r => squadIds.Contains(r.SquadId) && r.Status == RegistrationStatus.Paid)
            .Select(r => new { r.SquadId, r.BowlerId, r.Bowler.Name, r.Bowler.Gender, r.Bowler.DateOfBirth })
            .ToListAsync(cancellationToken);

        // Side cuts only label score rows, and with no scores there are none.
        IReadOnlyCollection<TournamentSideCut> sideCuts = scores.Count == 0
            ? []
            : await LoadSideCutsAsync(id, tournament.TournamentType, tournament.StartDate, cancellationToken);

        var bowlers = scores.Select(s => new Competitor(s.BowlerId.Value, s.Name, s.Gender, s.DateOfBirth))
            .Concat(paid.Select(p => new Competitor(p.BowlerId.Value, p.Name, p.Gender, p.DateOfBirth)))
            .DistinctBy(b => b.Id)
            .ToDictionary(b => b.Id);

        // Name order goes into the calculator, which keeps it for full ties and for bowlers with no scores.
        IComparer<Ulid> byName = Comparer<Ulid>.Create((x, y) =>
        {
            var (left, right) = (bowlers[x].Name, bowlers[y].Name);
            var last = StringComparer.OrdinalIgnoreCase.Compare(left.LastName, right.LastName);
            return last != 0 ? last : StringComparer.OrdinalIgnoreCase.Compare(left.FirstName, right.FirstName);
        });

        var paidBySquad = paid.ToLookup(p => p.SquadId, p => p.BowlerId.Value);
        var scoresBySquad = scores.ToLookup(s => s.SquadId);

        var fields = squads.ConvertAll(squad => new SquadField(
            squad.Id,
            [.. paidBySquad[squad.Id].Order(byName)],
            [
                .. scoresBySquad[squad.Id]
                    .GroupBy(s => s.BowlerId.Value)
                    .OrderBy(g => g.Key, byName)
                    .Select(g => new CompetitorGames(
                        g.Key,
                        [.. g.OrderBy(s => s.GameNumber).Select(s => new GameScore(s.GameNumber, s.Score))]))
            ]));

        var standings = SquadCutCalculatorFactory.For(tournament.TournamentType)
            .Calculate(fields, tournament.GamesPerSquad, tournament.SquadCutRatio);

        return new SquadStandingsReading(true, squadIds,
            [.. standings.Select((squad, index) => ToDto(squad, squads[index].BowlingDateTimeUtc, bowlers, sideCuts))]);
    }

    // A tournament from before 2026 with none of its own uses its type's starting set. From 2026 on, tournaments were
    // given their own, so none means none.
    private async Task<IReadOnlyCollection<TournamentSideCut>> LoadSideCutsAsync(
        TournamentId id, TournamentType type, DateOnly startDate, CancellationToken cancellationToken)
    {
        var own = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == id)
            .SelectMany(t => t.SideCuts)
            .Include(s => s.SideCut.CriteriaGroups).ThenInclude(g => g.Criteria)
            .ToListAsync(cancellationToken);

        if (own.Count > 0 || startDate.Year >= FirstYearWithOwnSideCuts)
        {
            return own;
        }

        var defined = await appDbContext.Set<SideCut>()
            .AsNoTracking()
            .Include(s => s.CriteriaGroups).ThenInclude(g => g.Criteria)
            .ToListAsync(cancellationToken);

        return
        [
            .. StartingSideCuts.Resolve(type, defined).Select(setting => TournamentSideCut.Create(
                setting.SideCutId, setting.Priority, setting.Ratio,
                defined.Single(s => s.Id == setting.SideCutId)).Value)
        ];
    }

    private static SquadStandingsDto ToDto(
        SquadStandings squad, DateTimeOffset bowlingUtc,
        Dictionary<Ulid, Competitor> bowlers, IReadOnlyCollection<TournamentSideCut> sideCuts)
    {
        // Ages count on the day the squad bowls.
        var date = EasternTimeZone.DateOf(bowlingUtc);
        var columns = squad.GamesPerSquad ?? 0;
        var marks = SquadScoreMarks.For(squad);

        SquadScoreRowDto Row(Standing standing)
        {
            var bowler = bowlers[standing.CompetitorId];
            var placement = SideCutPlacement.Place(sideCuts, bowler.Gender, bowler.DateOfBirth, date);
            var sideCut = sideCuts.FirstOrDefault(s => s.SideCutId == placement.SideCutId)?.SideCut;
            var width = Math.Max(columns, standing.Games.Count == 0 ? 0 : standing.Games.Max(g => g.GameNumber));
            var games = new int?[width];
            foreach (var game in standing.Games)
            {
                games[game.GameNumber - 1] = game.Score;
            }

            return new SquadScoreRowDto
            {
                BowlerName = bowler.Name.ToDisplayName(),
                SideCutAbbreviation = sideCut?.Abbreviation,
                SideCutName = sideCut?.Name,
                SideCutColor = sideCut is null ? null : ColorTranslator.ToHtml(sideCut.Indicator),
                Games = games,
                Total = standing.Total,
                Advances = standing.Advances,
                AdvancedInSquadId = standing.AdvancedInSquadId,
                OverUnder = marks[standing.CompetitorId].OverUnder,
                HighGames = marks[standing.CompetitorId].HighGames,
                BigBlockGames = marks[standing.CompetitorId].BigBlockGames
            };
        }

        return new SquadStandingsDto
        {
            SquadId = squad.SquadId,
            StartsAt = TimeZoneInfo.ConvertTime(bowlingUtc, EasternTimeZone.Instance),
            GamesPerSquad = squad.GamesPerSquad,
            Entries = squad.Entries,
            Spots = squad.Spots,
            Advancing = squad.Advancing,
            CutScore = squad.CutScore,
            Finished = [.. squad.Finished.Select(Row)],
            DidNotFinish = [.. squad.DidNotFinish.Select(Row)],
            IsPartlyImported = squad.IsPartlyImported,
            RowsAboveCut = squad.RowsAboveCut
        };
    }

    private sealed record Competitor(Ulid Id, Name Name, Gender? Gender, DateOnly? DateOfBirth);
}