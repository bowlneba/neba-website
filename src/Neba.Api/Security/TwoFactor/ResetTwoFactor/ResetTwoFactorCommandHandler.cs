using ErrorOr;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorCommandHandler(
    UserManager<ApplicationUser> userManager,
    SecurityDbContext securityDbContext,
    LockedUserTransaction transaction,
    TwoFactorRemover remover,
    TwoFactorNotifier notifier,
    IDiscordNotifier discordNotifier,
    ILogger<ResetTwoFactorCommandHandler> logger)
    : ICommandHandler<ResetTwoFactorCommand, Deleted>
{
    private const string AlreadyOffResult = "already_off";

    private static readonly string NormalizedAdminRole = Roles.Admin.ToUpperInvariant();

    public async Task<ErrorOr<Deleted>> HandleAsync(ResetTwoFactorCommand command, CancellationToken cancellationToken)
    {
        if (command.UserId == command.CallerUserId)
        {
            return Refuse(command, ResetTwoFactorErrors.OwnAccount, "own_account");
        }

        // A missing user is already reset, as with any delete.
        var result = await transaction.ExecuteAsync<Outcome>(
            command.UserId,
            new Outcome(ResetUser: null),
            (user, ct) => ResetAsync(user, command.CallerUserId, ct),
            cancellationToken);

        if (result.IsError)
        {
            return Refuse(command, result.FirstError, "admin_only");
        }

        if (result.Value.ResetUser is not { } reset)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.ResetAction, AlreadyOffResult);
            return Result.Deleted;
        }

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.ResetAction, SecurityMetrics.SuccessResult);
        logger.LogTwoFactorReset(command.UserId, command.CallerUserId);

        await notifier.NotifyResetAsync(reset);

        // The change is committed, so a cancelled request must not skip the alert.
        await discordNotifier.NotifyAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Two-factor sign-in reset",
                "Staff reset a user's two-factor sign-in.",
                new Dictionary<string, string>
                {
                    ["UserId"] = command.UserId.ToString(),
                    ["ResetByUserId"] = command.CallerUserId.ToString()
                }),
            CancellationToken.None);

        return Result.Deleted;
    }

    private Error Refuse(ResetTwoFactorCommand command, Error error, string result)
    {
        logger.LogTwoFactorResetRefused(command.UserId, command.CallerUserId, error.Code);
        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.ResetAction, result);
        return error;
    }

    private async Task<ErrorOr<Outcome>> ResetAsync(
        ApplicationUser user, Ulid callerUserId, CancellationToken cancellationToken)
    {
        // Both roles come from the store, so a demotion applies at once.
        if (await IsAdminAsync(user.Id, cancellationToken) && !await IsAdminAsync(callerUserId, cancellationToken))
        {
            return ResetTwoFactorErrors.AdminOnly;
        }

        if (!user.TwoFactorEnabled)
        {
            return new Outcome(ResetUser: null);
        }

        await remover.RemoveAsync(user);
        await RefreshTokenStore.RemoveAsync(userManager, user);

        return new Outcome(user);
    }

    private Task<bool> IsAdminAsync(Ulid userId, CancellationToken cancellationToken)
        => securityDbContext.UserRoles.AnyAsync(
            userRole => userRole.UserId == userId
                && securityDbContext.Roles.Any(role => role.Id == userRole.RoleId
                    && role.NormalizedName == NormalizedAdminRole),
            cancellationToken);

    private sealed record Outcome(ApplicationUser? ResetUser);
}

internal static partial class ResetTwoFactorCommandHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Two-factor sign-in of user {UserId} reset by {CallerUserId}")]
    public static partial void LogTwoFactorReset(
        this ILogger<ResetTwoFactorCommandHandler> logger, Ulid userId, Ulid callerUserId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Two-factor reset of user {UserId} by {CallerUserId} refused: {ErrorCode}")]
    public static partial void LogTwoFactorResetRefused(
        this ILogger<ResetTwoFactorCommandHandler> logger, Ulid userId, Ulid callerUserId, string errorCode);
}