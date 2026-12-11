using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed class SignInWithTwoFactorCommandHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    SessionStarter sessionStarter,
    TwoFactorNotifier notifier,
    ILogger<SignInWithTwoFactorCommandHandler> logger)
    : ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto>
{
    public async Task<ErrorOr<SignInWithTwoFactorDto>> HandleAsync(
        SignInWithTwoFactorCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<SignedIn>(
            command.UserId,
            TwoFactorErrors.InvalidChallenge,
            (user, ct) => SignInAsync(user, command, ct),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorSignIn(SecurityMetrics.ResultOf(result.FirstError), command.IsRecoveryCode);
            logger.LogTwoFactorSignInRefused(command.UserId, result.FirstError.Code, command.IsRecoveryCode);
            return result.Errors;
        }

        var signedIn = result.Value;

        SecurityMetrics.RecordTwoFactorSignIn(SecurityMetrics.SuccessResult, command.IsRecoveryCode);
        logger.LogTwoFactorSignInSucceeded(command.UserId, command.IsRecoveryCode);

        if (command.IsRecoveryCode)
        {
            await notifier.NotifyRecoveryCodeUsedAsync(signedIn.User, signedIn.RecoveryCodesLeft);
        }

        return new SignInWithTwoFactorDto
        {
            Tokens = signedIn.Tokens,
            UserId = signedIn.User.Id,
            Email = signedIn.User.Email!
        };
    }

    private async Task<ErrorOr<SignedIn>> SignInAsync(
        ApplicationUser user, SignInWithTwoFactorCommand command, CancellationToken cancellationToken)
    {
        // The challenge is judged before lockout, so lock state shows only to someone who proved the password.
        var challengeValid = await userManager.VerifyUserTokenAsync(
            user, SignInChallengeTokenProvider.ProviderName, SignInChallengeTokenProvider.Purpose, command.Challenge);

        if (!challengeValid || !user.TwoFactorEnabled || !await signInManager.CanSignInAsync(user))
        {
            return TwoFactorErrors.InvalidChallenge;
        }

        var verification = await verifier.VerifyCodeAsync(user, command.Code, command.IsRecoveryCode);

        if (verification.IsError)
        {
            return verification.Errors;
        }

        // A new stamp spends this challenge.
        (await userManager.UpdateSecurityStampAsync(user)).EnsureSucceeded("spend the sign-in challenge");
        (await userManager.ResetAccessFailedCountAsync(user)).EnsureSucceeded("reset the failed count");

        var tokens = await sessionStarter.StartAsync(user, AuthenticationMethods.TwoFactor, null, cancellationToken);
        var codesLeft = command.IsRecoveryCode ? await userManager.CountRecoveryCodesAsync(user) : 0;

        return new SignedIn(user, tokens, codesLeft);
    }

    private sealed record SignedIn(ApplicationUser User, TokenPair Tokens, int RecoveryCodesLeft);
}

internal static partial class SignInWithTwoFactorCommandHandlerLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "User {UserId} signed in with two factors. Recovery code: {IsRecoveryCode}")]
    public static partial void LogTwoFactorSignInSucceeded(
        this ILogger<SignInWithTwoFactorCommandHandler> logger, Ulid userId, bool isRecoveryCode);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Two-factor sign-in refused for user {UserId}: {ErrorCode}. Recovery code: {IsRecoveryCode}")]
    public static partial void LogTwoFactorSignInRefused(
        this ILogger<SignInWithTwoFactorCommandHandler> logger, Ulid userId, string errorCode, bool isRecoveryCode);
}