using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier,
    ILogger<StartTwoFactorSetupCommandHandler> logger)
    : ICommandHandler<StartTwoFactorSetupCommand, TwoFactorSetupDto>
{
    private const string Issuer = "BowlNEBA";

    public async Task<ErrorOr<TwoFactorSetupDto>> HandleAsync(
        StartTwoFactorSetupCommand command, CancellationToken cancellationToken)
    {
        var result = await transaction.ExecuteAsync<TwoFactorSetupDto>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, _) => CreatePendingKeyAsync(user, command.Password),
            cancellationToken);

        if (result.IsError)
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.SetupStartedAction, SecurityMetrics.ResultOf(result.FirstError));
            logger.LogTwoFactorSetupRefused(command.UserId, result.FirstError.Code);
        }
        else
        {
            SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.SetupStartedAction, SecurityMetrics.SuccessResult);
            logger.LogTwoFactorSetupStarted(command.UserId);
        }

        return result;
    }

    private async Task<ErrorOr<TwoFactorSetupDto>> CreatePendingKeyAsync(ApplicationUser user, string password)
    {
        // A new key would overwrite the one the user signs in with.
        if (user.TwoFactorEnabled)
        {
            return TwoFactorErrors.AlreadyOn;
        }

        var check = await verifier.VerifyPasswordAsync(user, password);

        if (check.IsError)
        {
            return check.Errors;
        }

        (await userManager.ResetAuthenticatorKeyAsync(user)).EnsureSucceeded("create an authenticator key");

        var key = await userManager.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException("The new authenticator key could not be read.");

        return new TwoFactorSetupDto { SharedKey = key, AuthenticatorUri = BuildUri(user.Email!, key) };
    }

    // The format authenticator apps read. Identity has no builder for it.
    private static Uri BuildUri(string email, string key)
        => new($"otpauth://totp/{Issuer}:{Uri.EscapeDataString(email)}?secret={key}&issuer={Issuer}&digits=6");
}

internal static partial class StartTwoFactorSetupCommandHandlerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} started setting up two-factor sign-in")]
    public static partial void LogTwoFactorSetupStarted(
        this ILogger<StartTwoFactorSetupCommandHandler> logger, Ulid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Two-factor setup refused for user {UserId}: {ErrorCode}")]
    public static partial void LogTwoFactorSetupRefused(
        this ILogger<StartTwoFactorSetupCommandHandler> logger, Ulid userId, string errorCode);
}
