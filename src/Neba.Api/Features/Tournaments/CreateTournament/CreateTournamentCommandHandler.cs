using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.CreateTournament;

internal sealed class CreateTournamentCommandHandler(
    AppDbContext appDbContext,
    IFusionCache cache,
    ILogger<CreateTournamentCommandHandler> logger)
    : ICommandHandler<CreateTournamentCommand, TournamentId>
{
    public async Task<ErrorOr<TournamentId>> HandleAsync(CreateTournamentCommand command, CancellationToken cancellationToken)
    {
        var seasonResult = await TournamentSeasonResolver.ResolveAsync(
            appDbContext, command.StartDate, command.EndDate, command.BowlingCenterId, cancellationToken);

        if (seasonResult.IsError)
        {
            return seasonResult.Errors;
        }

        var season = seasonResult.Value;

        var previousTournament = await PreviousTournamentResolver.ResolveAsync(
            appDbContext, command.PreviousTournamentId, null, cancellationToken);

        if (previousTournament.IsError)
        {
            return previousTournament.Errors;
        }

        var logoClaim = await TournamentLogoClaim.EnsureClaimableAsync(
            appDbContext, command.Logo, null, cancellationToken);

        if (logoClaim.IsError)
        {
            return logoClaim.Errors;
        }

        var tournamentResult = Tournament.Create(
            name: command.Name,
            tournamentType: command.TournamentType,
            startDate: command.StartDate,
            endDate: command.EndDate,
            seasonId: season.Id,
            statsEligible: command.StatsEligible,
            entryFee: command.EntryFee,
            bowlingCenterId: command.BowlingCenterId,
            externalRegistrationUrl: command.ExternalRegistrationUrl,
            logo: command.Logo,
            patternLengthCategory: command.PatternLengthCategory,
            patternRatioCategory: command.PatternRatioCategory,
            nebaAddedMoney: command.NebaAddedMoney,
            previousTournament: previousTournament.Value);

        if (tournamentResult.IsError)
        {
            return tournamentResult.Errors;
        }

        var tournament = tournamentResult.Value;

        await appDbContext.Tournaments.AddAsync(tournament, cancellationToken);

        await TournamentPendingUploadCleaner.RemoveClaimedAsync(appDbContext, tournament.Logo, cancellationToken);

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintException ex) when (PreviousTournamentResolver.IsPreviousTournamentViolation(ex))
        {
            // Another request took the same previous tournament between the resolver's check and this save.
            logger.LogPreviousTournamentAlreadyUsed(ex, command.PreviousTournamentId!.Value);
            return TournamentErrors.PreviousTournamentAlreadyUsed(command.PreviousTournamentId.Value);
        }

        await cache.RemoveByTagAsync($"neba:tournaments:{season.Id}", token: cancellationToken);

        await TournamentSuccessorCacheEviction.EvictPredecessorSeasonsAsync(
            appDbContext, cache, [tournament.PreviousTournamentId], cancellationToken);

        return tournament.Id;
    }
}

internal static partial class CreateTournamentCommandHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Tournament not created: another tournament already follows previous tournament {PreviousTournamentId}.")]
    public static partial void LogPreviousTournamentAlreadyUsed(this ILogger<CreateTournamentCommandHandler> logger, Exception exception, TournamentId previousTournamentId);
}