using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Storage;

namespace Neba.Api.Features.Tournaments;

/// <summary>A side prize fund as the public pages see it. Each use case maps it onto its own DTO.</summary>
internal sealed record PublicSidePrizeFund(
    TournamentId TournamentId,
    string Name,
    int? MinimumAge,
    int? MaximumAge,
    string? Gender,
    decimal Total,
    IReadOnlyCollection<PublicSidePrizeFundSource> Sources,
    IReadOnlyCollection<PublicSidePrizeFundPlace> Places,
    IReadOnlyCollection<PublicSidePrizeFundWinner> Winners);

/// <summary>One line of a fund's money. NEBA's has no slug or logo.</summary>
internal sealed record PublicSidePrizeFundSource(string Name, string? SponsorSlug, Uri? LogoUrl, decimal Amount);

internal sealed record PublicSidePrizeFundPlace(int Place, decimal Amount);

internal sealed record PublicSidePrizeFundWinner(string BowlerId, string Name, int Place, decimal Amount);

internal static class PublicSidePrizeFunds
{
    private const string NebaSourceName = "NEBA";

    /// <summary>The funds of the given tournaments in one query, ordered by name.</summary>
    public static async Task<ILookup<TournamentId, PublicSidePrizeFund>> LoadAsync(
        AppDbContext appDbContext,
        IFileStorageService fileStorageService,
        IReadOnlyCollection<TournamentId> tournamentIds,
        CancellationToken cancellationToken)
    {
        var rows = await appDbContext.SidePrizeFunds
            .AsNoTracking()
            .Where(fund => tournamentIds.Contains(fund.TournamentId))
            .Select(fund => new
            {
                fund.TournamentId,
                fund.Name,
                fund.MinimumAge,
                fund.MaximumAge,
                fund.Gender,
                fund.NebaMoney,
                Sponsors = fund.Contributions.Select(line => new
                {
                    line.Sponsor.Name,
                    line.Sponsor.Slug,
                    LogoContainer = line.Sponsor.Logo != null ? line.Sponsor.Logo.Container : null,
                    LogoPath = line.Sponsor.Logo != null ? line.Sponsor.Logo.Path : null,
                    line.Amount
                }).ToList(),
                Places = fund.Places.Select(place => new { place.Place, place.Amount }).ToList(),
                Winners = fund.Winners
                    .Select(winner => new { winner.BowlerId, winner.Bowler.Name, winner.Place, winner.Amount })
                    .ToList()
            })
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return rows
            .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .Select(row =>
            {
                List<PublicSidePrizeFundSource> sources =
                [
                    .. row.Sponsors
                        .OrderBy(line => line.Name, StringComparer.OrdinalIgnoreCase)
                        .Select(line => new PublicSidePrizeFundSource(
                            line.Name,
                            line.Slug,
                            line.LogoContainer is not null && line.LogoPath is not null
                                ? fileStorageService.GetBlobUri(line.LogoContainer, line.LogoPath)
                                : null,
                            line.Amount))
                ];

                if (row.NebaMoney > 0)
                {
                    sources.Add(new PublicSidePrizeFundSource(NebaSourceName, null, null, row.NebaMoney));
                }

                return new PublicSidePrizeFund(
                    row.TournamentId,
                    row.Name,
                    row.MinimumAge,
                    row.MaximumAge,
                    row.Gender?.Name,
                    sources.Sum(source => source.Amount),
                    sources,
                    [.. row.Places.OrderBy(p => p.Place).Select(p => new PublicSidePrizeFundPlace(p.Place, p.Amount))],
                    [.. row.Winners
                        .OrderBy(w => w.Place)
                        .ThenBy(w => w.Name.LastName, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(w => w.Name.FirstName, StringComparer.OrdinalIgnoreCase)
                        .Select(w => new PublicSidePrizeFundWinner(
                            w.BowlerId.ToString(), w.Name.ToDisplayName(), w.Place, w.Amount))]);
            })
            .ToLookup(fund => fund.TournamentId);
    }
}