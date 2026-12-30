using System.Globalization;

using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

internal sealed class PrintSquadScoresQueryHandler(
    SquadStandingsReader reader,
    ReportHeadingReader headingReader,
    TimeProvider timeProvider)
    : IQueryHandler<PrintSquadScoresQuery, ErrorOr<SquadScoreSheetFileDto>>
{
    public async Task<ErrorOr<SquadScoreSheetFileDto>> HandleAsync(
        PrintSquadScoresQuery query, CancellationToken cancellationToken)
    {
        var sheet = await BuildSheetAsync(query, cancellationToken);

        if (sheet.IsError)
        {
            return sheet.Errors;
        }

        var fileName = string.Create(
            CultureInfo.InvariantCulture, $"squad-scores-{sheet.Value.Standings.StartsAt:yyyy-MM-dd-HHmm}.pdf");

        return new SquadScoreSheetFileDto(SquadScoreSheetDocument.Generate(sheet.Value), fileName);
    }

    // What goes on the sheet, apart from how it prints.
    internal async Task<ErrorOr<SquadScoreSheetDto>> BuildSheetAsync(
        PrintSquadScoresQuery query, CancellationToken cancellationToken)
    {
        var reading = await reader.ReadAsync(query.TournamentId, cancellationToken);

        if (reading.IsError)
        {
            return reading.Errors;
        }

        var standings = FindPrintable(reading.Value, query.SquadId);

        if (standings.IsError)
        {
            return standings.Errors;
        }

        var header = await headingReader.ReadAsync(query.TournamentId, cancellationToken);

        return new SquadScoreSheetDto
        {
            TournamentName = header.TournamentName,
            BowlingCenterName = header.BowlingCenterName,
            Logo = header.Logo,
            PrintedAt = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), EasternTimeZone.Instance),
            Standings = standings.Value,
            SquadStarts = reading.Value.Squads.ToDictionary(s => s.SquadId, s => s.StartsAt)
        };
    }

    // The squad's standings, when there is at least one bowler to put on the sheet.
    private static ErrorOr<SquadStandingsDto> FindPrintable(SquadStandingsReading reading, SquadId squadId)
    {
        if (!reading.SquadIds.Contains(squadId))
        {
            return TournamentErrors.SquadNotFound(squadId);
        }

        var standings = reading.Squads.SingleOrDefault(s => s.SquadId == squadId);

        return standings is null || standings.Finished.Count + standings.DidNotFinish.Count == 0
            ? TournamentErrors.NoSquadScoresToPrint(squadId)
            : standings;
    }
}
