using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed class StartTwoFactorSetupCommandHandler(
    UserManager<ApplicationUser> userManager,
    LockedUserTransaction transaction,
    SecondFactorVerifier verifier)
    : ICommandHandler<StartTwoFactorSetupCommand, TwoFactorSetupDto>
{
    private const string Issuer = "BowlNEBA";

    public Task<ErrorOr<TwoFactorSetupDto>> HandleAsync(
        StartTwoFactorSetupCommand command, CancellationToken cancellationToken)
        => transaction.ExecuteAsync<TwoFactorSetupDto>(
            command.UserId,
            TwoFactorErrors.UserNotFound,
            (user, _) => CreatePendingKeyAsync(user, command.Password),
            cancellationToken);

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