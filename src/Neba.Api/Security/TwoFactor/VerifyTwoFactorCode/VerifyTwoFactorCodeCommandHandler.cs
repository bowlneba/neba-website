using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;

internal sealed class VerifyTwoFactorCodeCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<VerifyTwoFactorCodeCommandHandler> logger)
    : ICommandHandler<VerifyTwoFactorCodeCommand, VerifyTwoFactorCodeDto>
{
    public async Task<ErrorOr<VerifyTwoFactorCodeDto>> HandleAsync(
        VerifyTwoFactorCodeCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<Verified>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, ct) => VerifyAsync(user, command, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.CodeVerifiedAction, SecurityMetrics.ResultOf(result.FirstError));
            logger.LogCodeRefused(command.UserId, result.FirstError.Code, command.IsRecoveryCode);
            return result.Errors;
        }

        var verified = result.Value;

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.CodeVerifiedAction, SecurityMetrics.SuccessResult);
        logger.LogCodeAccepted(command.UserId, command.IsRecoveryCode);

        if (command.IsRecoveryCode)
        {
            await notifier.NotifyRecoveryCodeUsedAsync(verified.User, verified.RecoveryCodesLeft);
        }

        return new VerifyTwoFactorCodeDto
        {
            Tokens = verified.Tokens,
            UserId = verified.User.Id,
            Email = verified.User.Email!
        };
    }

    private async Task<ErrorOr<Verified>> VerifyAsync(
        ApplicationUser user, VerifyTwoFactorCodeCommand command, CancellationToken cancellationToken)
    {
        if (!user.TwoFactorEnabled)
        {
            return TwoFactorErrors.NotOn;
        }

        var verification = await verifier.VerifyCodeAsync(user, command.Code, command.IsRecoveryCode);

        if (verification.IsError)
        {
            return verification.Errors;
        }

        // No new security stamp: there is no challenge to spend, and the caller's other sessions stay valid
        // until the new refresh record replaces theirs, as after a password change.
        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        var tokens = await sessionStarter.StartWithCodeAsync(user, cancellationToken);
        var codesLeft = command.IsRecoveryCode ? await userManager.CountRecoveryCodesAsync(user) : 0;

        return new Verified(user, tokens, codesLeft);
    }

    private sealed record Verified(ApplicationUser User, TokenPair Tokens, int RecoveryCodesLeft);
}

internal static partial class VerifyTwoFactorCodeCommandHandlerLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "User {UserId} proved their second factor. Recovery code: {IsRecoveryCode}")]
    public static partial void LogCodeAccepted(
        this ILogger<VerifyTwoFactorCodeCommandHandler> logger, Ulid userId, bool isRecoveryCode);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Two-factor code refused for user {UserId}: {ErrorCode}. Recovery code: {IsRecoveryCode}")]
    public static partial void LogCodeRefused(
        this ILogger<VerifyTwoFactorCodeCommandHandler> logger, Ulid userId, string errorCode, bool isRecoveryCode);
}
