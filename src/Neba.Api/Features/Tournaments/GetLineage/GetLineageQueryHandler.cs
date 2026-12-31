using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetLineage;

internal sealed class GetLineageQueryHandler(AppDbContext appDbContext, LineageReader reader)
    : IQueryHandler<GetLineageQuery, ErrorOr<LineageDto>>
{
    public async Task<ErrorOr<LineageDto>> HandleAsync(GetLineageQuery query, CancellationToken cancellationToken)
    {
        var saved = await appDbContext.TournamentLineages
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.TournamentId == query.TournamentId, cancellationToken);

        var read = await reader.ReadAsync(query.TournamentId, saved?.TypedFinalsGames, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        var games = read.Value.Games;
        var official = saved?.Official;
        var donationNow = saved is null ? TournamentLineage.DefaultTrophyDonation : saved.TrophyDonation;

        // Staff may have deleted the saved PDF; then there is no file to open.
        if (official?.ArtifactId is { } artifactId
            && !await appDbContext.TournamentArtifacts.AnyAsync(a => a.Id == artifactId, cancellationToken))
        {
            official = official with { ArtifactId = null };
        }

        // Loaded figures and a deleted PDF are never compared: there is no file to replace. The amount covers a changed rate or donation.
        var differs = official?.ArtifactId is not null
            && (games.TotalGames != official.TotalGames
                || Owed(games.TotalGames, saved!.LineageRate, donationNow) != official.AmountOwed);

        return new LineageDto
        {
            LineageRate = saved?.LineageRate,
            TrophyDonation = donationNow,
            TypedFinalsGames = saved?.TypedFinalsGames,
            Games = games,
            Official = official,
            OfficialDiffers = differs
        };
    }

    private static decimal? Owed(int? games, decimal? rate, decimal? donation)
        => games is { } total && rate is { } each
            ? LineageFigures.Owed(LineageFigures.AmountFor(total, each), donation)
            : null;
}