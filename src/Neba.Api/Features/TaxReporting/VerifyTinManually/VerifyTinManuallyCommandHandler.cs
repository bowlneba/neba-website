using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Identity;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.VerifyTinManually;

internal sealed class VerifyTinManuallyCommandHandler(
    AppDbContext db,
    TinProfiles profiles,
    ICurrentUserService currentUser,
    TimeProvider clock,
    ILogger<VerifyTinManuallyCommandHandler> logger)
    : ICommandHandler<VerifyTinManuallyCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(VerifyTinManuallyCommand command, CancellationToken cancellationToken)
    {
        using var held = await profiles.LockAsync(command.BowlerId, cancellationToken);

        if (held is null)
        {
            return TinProfileErrors.Busy;
        }

        if (!await db.Bowlers.AnyAsync(bowler => bowler.Id == command.BowlerId, cancellationToken))
        {
            return TaxReportingErrors.BowlerNotFound(command.BowlerId);
        }

        var profile = await profiles.FindAsync(command.BowlerId, cancellationToken);
        await profiles.TrackBowlerAsync(command.BowlerId, cancellationToken);
        var current = await profiles.ReadFingerprintAsync(command.BowlerId, cancellationToken);

        if (profile is null || current is null)
        {
            return TinProfileErrors.NotFailed;
        }

        if (profile.Version != command.Version)
        {
            return TinProfileErrors.ConcurrentChange;
        }

        var verified = profile.VerifyManually(
            current, command.Reason, currentUser.ActorId, command.PerformedByName, clock.GetUtcNow());

        if (verified.IsError)
        {
            return verified.Errors;
        }

        await profiles.TouchBowlerAsync(command.BowlerId, cancellationToken);
        var saved = await profiles.SaveOrConflictAsync(cancellationToken);

        if (saved.IsError)
        {
            return saved.Errors;
        }

        logger.LogTinVerifiedManually(command.BowlerId);

        return Result.Updated;
    }
}
internal static partial class VerifyTinManuallyLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowler {BowlerId}'s name and SSN were verified manually.")]
    public static partial void LogTinVerifiedManually(
        this ILogger<VerifyTinManuallyCommandHandler> logger, BowlerId bowlerId);
}