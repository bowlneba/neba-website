using Microsoft.EntityFrameworkCore;

using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Storage;
using Neba.Api.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments;

/// <summary>What the heading of a tournament's printed report says.</summary>
/// <param name="TournamentName">The tournament's name.</param>
/// <param name="BowlingCenterName">Null when it has none.</param>
/// <param name="StartDate">The first day.</param>
/// <param name="EndDate">The last day.</param>
/// <param name="Logo">PNG bytes; null prints the NEBA logo alone.</param>
internal sealed record TournamentReportHeading(
    string TournamentName, string? BowlingCenterName, DateOnly StartDate, DateOnly EndDate, byte[]? Logo);

/// <summary>Reads a tournament's report heading, with its logo.</summary>
internal sealed class ReportHeadingReader(
    AppDbContext appDbContext,
    IFileStorageService fileStorageService,
    IImageResizer imageResizer,
    IFusionCache cache,
    ILogger<ReportHeadingReader> logger)
{
    /// <summary>The tournament must exist.</summary>
    public async Task<TournamentReportHeading> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var header = await appDbContext.Tournaments
            .AsNoTracking()
            // A past tournament's center may have closed since.
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.Name,
                t.StartDate,
                t.EndDate,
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

        return new TournamentReportHeading(
            header.Name,
            header.CenterName,
            header.StartDate,
            header.EndDate,
            await LoadLogoAsync(container, path, cancellationToken));
    }

    // A missing or unreadable logo must not stop a report from printing.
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
            logger.LogReportLogoUnavailable(ex, container, path);
            return null;
        }
    }
}

internal static partial class ReportHeadingReaderLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning,
        Message = "A report printed without its logo: {Container}/{Path} could not be read.")]
    public static partial void LogReportLogoUnavailable(
        this ILogger<ReportHeadingReader> logger, Exception exception, string container, string path);
}
