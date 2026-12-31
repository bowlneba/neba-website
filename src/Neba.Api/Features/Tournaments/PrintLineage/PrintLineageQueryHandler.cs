using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.LineageReports;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.PrintLineage;

internal sealed class PrintLineageQueryHandler(
    AppDbContext appDbContext, LineageReader reader, ReportHeadingReader headingReader, TimeProvider timeProvider)
    : IQueryHandler<PrintLineageQuery, ErrorOr<LineageFileDto>>
{
    public async Task<ErrorOr<LineageFileDto>> HandleAsync(
        PrintLineageQuery query, CancellationToken cancellationToken)
    {
        var saved = await appDbContext.TournamentLineages
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.TournamentId == query.TournamentId, cancellationToken);

        var read = await reader.ReadAsync(query.TournamentId, saved?.TypedFinalsGames, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        // Printing stores nothing.
        var sheet = LineageSheetBuilder.Build(
            await headingReader.ReadAsync(query.TournamentId, cancellationToken), read.Value.Games,
            saved?.LineageRate, saved is null ? TournamentLineage.DefaultTrophyDonation : saved.TrophyDonation,
            query.IncludeSquads, isEstimate: !read.Value.Games.IsFinal,
            TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), EasternTimeZone.Instance));

        return new LineageFileDto(
            LineageDocument.Generate(sheet), $"lineage-{read.Value.StartDate:yyyy-MM-dd}.pdf");
    }
}
