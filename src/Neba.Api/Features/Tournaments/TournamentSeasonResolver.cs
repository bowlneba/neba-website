using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

/// <summary>
/// Resolves the season a tournament's dates fall in and confirms an optional bowling center exists. Shared by
/// the create and edit command handlers.
/// </summary>
internal static class TournamentSeasonResolver
{
    public static async Task<ErrorOr<Season>> ResolveAsync(
        AppDbContext appDbContext,
        DateOnly startDate,
        DateOnly endDate,
        CertificationNumber? bowlingCenterId,
        CancellationToken cancellationToken)
    {
        var season = await appDbContext.Seasons
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.StartDate <= startDate && s.EndDate >= endDate, cancellationToken);

        if (season is null)
        {
            return TournamentErrors.NoSeasonForDates(startDate, endDate);
        }

        if (bowlingCenterId is { } certificationNumber
            && !await appDbContext.BowlingCenters.AnyAsync(bc => bc.CertificationNumber == certificationNumber, cancellationToken))
        {
            return TournamentErrors.BowlingCenterNotFound(certificationNumber);
        }

        return season;
    }
}
