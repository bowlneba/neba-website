using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed class ReplaceRecoveryCodesCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<ReplaceRecoveryCodesCommandHandler> logger)
    : ICommandHandler<ReplaceRecoveryCodesCommand, ReplaceRecoveryCodesDto>
{
    public async Task<ErrorOr<ReplaceRecoveryCodesDto>> HandleAsync(
        ReplaceRecoveryCodesCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<Replaced>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, ct) => ReplaceAsync(user, command, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.CodesReplacedAction, SecurityMetrics.ResultOf(result.FirstError));
            return result.Errors;
        }

        var replaced = result.Value;

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.CodesReplacedAction, SecurityMetrics.SuccessResult);
        logger.LogRecoveryCodesReplaced(command.UserId, command.IsRecoveryCode);

        await notifier.NotifyRecoveryCodesReplacedAsync(replaced.User);

        if (command.IsRecoveryCode)
        {
            await notifier.NotifyRecoveryCodeUsedAsync(replaced.User, replaced.RecoveryCodes.Count);
        }

        return new ReplaceRecoveryCodesDto
        {
            RecoveryCodes = replaced.RecoveryCodes,
            Tokens = replaced.Tokens,
            UserId = replaced.User.Id,
            Email = replaced.User.Email!
        };
    }

    private async Task<ErrorOr<Replaced>> ReplaceAsync(
        ApplicationUser user, ReplaceRecoveryCodesCommand command, CancellationToken cancellationToken)
    {
        if (!user.TwoFactorEnabled)
        {
            return TwoFactorErrors.NotOn;
        }

        var password = await verifier.VerifyPasswordAsync(user, command.Password);

        if (password.IsError)
        {
            return password.Errors;
        }

        var code = await verifier.VerifyCodeAsync(user, command.Code, command.IsRecoveryCode);

        if (code.IsError)
        {
            return code.Errors;
        }

        var recoveryCodes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, TwoFactorLimits.RecoveryCodeCount)
            ?? throw new InvalidOperationException("The recovery codes could not be saved.");

        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        var methods = SessionAuthenticationMethods.Continue(command.CallerAuthenticationMethods, user.TwoFactorEnabled);
        var codeTime = SessionAuthenticationMethods.ContinueCodeTime(
            command.CallerAuthenticationMethods, command.CallerCodeAcceptedAt, user.TwoFactorEnabled);
        var tokens = await sessionStarter.StartAsync(user, methods, codeTime, cancellationToken);

        return new Replaced(user, [.. recoveryCodes], tokens);
    }

    private sealed record Replaced(ApplicationUser User, IReadOnlyCollection<string> RecoveryCodes, TokenPair Tokens);
}

internal static partial class ReplaceRecoveryCodesCommandHandlerLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Recovery codes replaced by user {UserId}. Recovery code used to confirm: {IsRecoveryCode}")]
    public static partial void LogRecoveryCodesReplaced(
        this ILogger<ReplaceRecoveryCodesCommandHandler> logger, Ulid userId, bool isRecoveryCode);
}