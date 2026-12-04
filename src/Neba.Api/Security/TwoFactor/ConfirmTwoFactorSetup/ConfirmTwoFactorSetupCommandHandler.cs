using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed class ConfirmTwoFactorSetupCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<ConfirmTwoFactorSetupCommandHandler> logger)
    : ICommandHandler<ConfirmTwoFactorSetupCommand, ConfirmTwoFactorSetupDto>
{
    private const int RecoveryCodeCount = 10;

    public async Task<ErrorOr<ConfirmTwoFactorSetupDto>> HandleAsync(
        ConfirmTwoFactorSetupCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<TurnedOn>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, ct) => TurnOnAsync(user, command.Code, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOnAction, SecurityMetrics.ResultOf(result.FirstError));
            return result.Errors;
        }

        var turnedOn = result.Value;

        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOnAction, SecurityMetrics.SuccessResult);
        logger.LogTwoFactorTurnedOn(command.UserId);

        await notifier.NotifyTurnedOnAsync(turnedOn.User);

        return new ConfirmTwoFactorSetupDto
        {
            RecoveryCodes = turnedOn.RecoveryCodes,
            Tokens = turnedOn.Tokens,
            UserId = turnedOn.User.Id,
            Email = turnedOn.User.Email!
        };
    }

    private async Task<ErrorOr<TurnedOn>> TurnOnAsync(ApplicationUser user, string code, CancellationToken cancellationToken)
    {
        if (user.TwoFactorEnabled)
        {
            return TwoFactorErrors.AlreadyOn;
        }

        // Asks only whether the row exists, so it needs no decryption.
        var storedKey = await userManager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.AuthenticatorKeyName);

        if (storedKey is null)
        {
            return TwoFactorErrors.NoPendingKey;
        }

        var verification = await verifier.VerifyCodeAsync(user, code, isRecoveryCode: false);

        if (verification.IsError)
        {
            return verification.Errors;
        }

        (await userManager.SetTwoFactorEnabledAsync(user, enabled: true)).EnsureSucceeded("turn two-factor on");

        var recoveryCodes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount)
            ?? throw new InvalidOperationException("The recovery codes could not be saved.");

        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        // Password only: this session has not signed in with a code. Replacing the refresh record ends the others.
        var tokens = await sessionStarter.StartAsync(user, AuthenticationMethods.PasswordOnly, cancellationToken);

        return new TurnedOn(user, [.. recoveryCodes], tokens);
    }

    private sealed record TurnedOn(ApplicationUser User, IReadOnlyCollection<string> RecoveryCodes, TokenPair Tokens);
}

internal static partial class ConfirmTwoFactorSetupCommandHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Two-factor sign-in turned on by user {UserId}")]
    public static partial void LogTwoFactorTurnedOn(this ILogger<ConfirmTwoFactorSetupCommandHandler> logger, Ulid userId);
}