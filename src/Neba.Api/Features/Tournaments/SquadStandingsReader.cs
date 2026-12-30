using System.Drawing;

using ErrorOr;

using Neba.Api.Database;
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
    private readonly QualifyingFieldReader _fieldReader = new(appDbContext);

    public async Task<ErrorOr<SquadStandingsReading>> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var found = await _fieldReader.ReadTournamentAsync(id, cancellationToken);

        if (found.IsError)
        {
            return found.Errors;
        }

        var tournament = found.Value;
        var squadIds = tournament.Squads.Select(s => s.Id).ToList();

        if (tournament.Status == TournamentStatus.Cancelled || !tournament.TournamentType.ShowsSquadScores)
        {
            return new SquadStandingsReading(false, squadIds, []);
        }

        var field = await _fieldReader.ReadFieldAsync(tournament, cancellationToken);

        var standings = SquadCutCalculatorFactory.For(tournament.TournamentType)
            .Calculate(field.Squads, tournament.GamesPerSquad, tournament.SquadCutRatio);

        // Side cuts only label score rows, and with no scores there are none.
        IReadOnlyCollection<TournamentSideCut> sideCuts = field.Squads.Any(squad => squad.Scored.Count > 0)
            ? await _fieldReader.ReadSideCutsAsync(tournament, cancellationToken)
            : [];

        return new SquadStandingsReading(true, squadIds,
            [.. standings.Select((squad, index) => ToDto(
                squad, tournament.Squads[index].BowlingDateTimeUtc, field.Bowlers, sideCuts))]);
    }

    private static SquadStandingsDto ToDto(
        SquadStandings squad, DateTimeOffset bowlingUtc,
        IReadOnlyDictionary<Ulid, QualifyingBowler> bowlers, IReadOnlyCollection<TournamentSideCut> sideCuts)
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
}