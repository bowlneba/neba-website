using System.Globalization;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Storage;
using Neba.Api.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

internal sealed class PrintSquadScoresQueryHandler(
    SquadStandingsReader reader,
    AppDbContext appDbContext,
    IFileStorageService fileStorageService,
    IImageResizer imageResizer,
    IFusionCache cache,
    TimeProvider timeProvider,
    ILogger<PrintSquadScoresQueryHandler> logger)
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

        var header = await appDbContext.Tournaments
            .AsNoTracking()
            // A past tournament's center may have closed since.
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .Where(t => t.Id == query.TournamentId)
            .Select(t => new
            {
                t.Name,
                CenterName = t.BowlingCenter != null ? t.BowlingCenter.Name : null,
                LogoContainer = t.Logo != null ? t.Logo.Container : null,
                LogoPath = t.Logo != null ? t.Logo.Path : null,
                Sponsors = t.Sponsors.Select(s => new
                {
                    s.TitleSponsor,
                    Container = s.Sponsor.Logo != null ? s.Sponsor.Logo.Container : null,
                    Path = s.Sponsor.Logo != null ? s.Sponsor.Logo.Path : null
                }).ToList()
            })
            .SingleAsync(cancellationToken);

        var (container, path) = TournamentLogoResolver.Resolve(
            header.LogoContainer,
            header.LogoPath,
            header.Sponsors.Select(s => (s.TitleSponsor, s.Container, s.Path)));

        return new SquadScoreSheetDto
        {
            TournamentName = header.Name,
            BowlingCenterName = header.CenterName,
            Logo = await LoadLogoAsync(container, path, cancellationToken),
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

    // A missing or unreadable logo must not stop the sheet from printing.
    private async Task<byte[]?> LoadLogoAsync(string? container, string? path, CancellationToken cancellationToken)
    {
        if (container is null || path is null)
        {
            return null;
        }

        try
        {
            // Every upload gets a new path, so a kept copy is never of an older logo.
            var descriptor = CacheDescriptors.Tournaments.ScoreSheetLogo(container, path);
            var kept = await cache.TryGetAsync<byte[]>(descriptor.Key, token: cancellationToken);

            if (kept.HasValue)
            {
                return kept.Value;
            }

            var stored = await fileStorageService.GetBytesAsync(container, path, cancellationToken);

            if (stored is null)
            {
                return null;
            }

            var png = await imageResizer.ToPngAsync(stored, cancellationToken);

            // A failure is not kept, so the next print tries again.
            if (png.IsError)
            {
                return null;
            }

            await cache.SetAsync(
                descriptor.Key, png.Value, TimeSpan.FromDays(7), descriptor.Tags, cancellationToken);

            return png.Value;
        }
        // Storage can also fail on the network or at sign-in, with other exception types.
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogScoreSheetLogoUnavailable(ex, container, path);
            return null;
        }
    }
}

internal static partial class PrintSquadScoresLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "The score sheet printed without its logo: {Container}/{Path} could not be read.")]
    public static partial void LogScoreSheetLogoUnavailable(
        this ILogger<PrintSquadScoresQueryHandler> logger, Exception exception, string container, string path);
}