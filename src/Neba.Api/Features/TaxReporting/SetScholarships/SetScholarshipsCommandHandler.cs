using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.TaxReporting.SetScholarships;

internal sealed class SetScholarshipsCommandHandler(
    AppDbContext db,
    IFusionCache cache,
    ILogger<SetScholarshipsCommandHandler> logger)
    : ICommandHandler<SetScholarshipsCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(SetScholarshipsCommand command, CancellationToken cancellationToken)
    {
        var ids = command.Marks.Select(mark => mark.TournamentId).ToList();

        var tournaments = await db.Tournaments
            .Include(tournament => tournament.Results.Where(result => result.BowlerId == command.BowlerId))
            .Where(tournament => ids.Contains(tournament.Id))
            .ToListAsync(cancellationToken);

        var dateOfBirth = await db.Bowlers
            .Where(bowler => bowler.Id == command.BowlerId)
            .Select(bowler => bowler.DateOfBirth)
            .SingleOrDefaultAsync(cancellationToken);

        foreach (var mark in command.Marks)
        {
            var tournament = tournaments.SingleOrDefault(entry => entry.Id == mark.TournamentId);

            // A tournament that ended in another year is not part of the year asked about.
            if (tournament is null || tournament.EndDate.Year != command.Year)
            {
                return TournamentResultErrors.NotFound;
            }

            var set = tournament.SetResultScholarship(command.BowlerId, mark.IsScholarship, dateOfBirth);

            // Nothing is saved, so one refusal leaves every prize as it was.
            if (set.IsError)
            {
                return set.Errors;
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        // The season's stats show how much of its prize money was scholarship.
        foreach (var seasonId in tournaments.Select(tournament => tournament.SeasonId).Distinct())
        {
            // The marks are saved, so a cancelled request must not leave the old figures.
            await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(seasonId), token: CancellationToken.None);
        }

        logger.LogScholarshipsSet(command.BowlerId, command.Year, command.Marks.Count);

        return Result.Updated;
    }
}

internal static partial class SetScholarshipsLogMessages
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Bowler {BowlerId}: {Count} scholarship marks of tax year {Year} saved.")]
    public static partial void LogScholarshipsSet(
        this ILogger<SetScholarshipsCommandHandler> logger, BowlerId bowlerId, int year, int count);
}