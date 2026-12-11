using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed class TurnOffTwoFactorCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    TwoFactorRemover remover,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<TurnOffTwoFactorCommandHandler> logger)
    : ICommandHandler<TurnOffTwoFactorCommand, TurnOffTwoFactorDto>
{
    private const string AlreadyOffResult = "already_off";

    public async Task<ErrorOr<TurnOffTwoFactorDto>> HandleAsync(
        TurnOffTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<TurnedOff>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, ct) => TurnOffAsync(user, command, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOffAction, SecurityMetrics.ResultOf(result.FirstError));
            return result.Errors;
        }

        var (user, tokens) = result.Value;

        if (tokens is null)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOffAction, AlreadyOffResult);
            return new TurnOffTwoFactorDto { Session = null };
        }

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOffAction, SecurityMetrics.SuccessResult);
        logger.LogTwoFactorTurnedOff(command.UserId, command.IsRecoveryCode);

        await notifier.NotifyTurnedOffAsync(user);

        if (command.IsRecoveryCode)
        {
            // No count: turning off deleted the rest.
            await notifier.NotifyRecoveryCodeUsedAsync(user, codesLeft: null);
        }

        return new TurnOffTwoFactorDto
        {
            Session = new NewSession { Tokens = tokens, UserId = user.Id, Email = user.Email! }
        };
    }

    private async Task<ErrorOr<TurnedOff>> TurnOffAsync(
        ApplicationUser user, TurnOffTwoFactorCommand command, CancellationToken cancellationToken)
    {
        // Nothing to change, so nothing is checked.
        if (!user.TwoFactorEnabled)
        {
            return new TurnedOff(user, Tokens: null);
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

        await remover.RemoveAsync(user);
        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        var tokens = await sessionStarter.StartAsync(user, AuthenticationMethods.PasswordOnly, null, cancellationToken);

        return new TurnedOff(user, tokens);
    }

    private sealed record TurnedOff(ApplicationUser User, TokenPair? Tokens);
}

internal static partial class TurnOffTwoFactorCommandHandlerLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Two-factor sign-in turned off by user {UserId}. Recovery code used to confirm: {IsRecoveryCode}")]
    public static partial void LogTwoFactorTurnedOff(
        this ILogger<TurnOffTwoFactorCommandHandler> logger, Ulid userId, bool isRecoveryCode);
}