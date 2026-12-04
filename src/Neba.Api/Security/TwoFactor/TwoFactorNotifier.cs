using System.Diagnostics.CodeAnalysis;

using Neba.Api.Email;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Emails;

namespace Neba.Api.Security.TwoFactor;

/// <summary>
/// Emails the owner about a change to two-factor sign-in. Best effort, and never cancelled: each call follows a
/// committed change.
/// </summary>
internal sealed class TwoFactorNotifier(
    IEmailSender emailSender,
    WebsiteSettings websiteSettings,
    ILogger<TwoFactorNotifier> logger)
{
    public Task NotifyTurnedOnAsync(ApplicationUser user)
        => SendAsync(user, "Two-factor sign-in is on for your BowlNEBA account",
            new TwoFactorTurnedOnEmail(websiteSettings.BaseUrl).ToHtmlBody());

    public Task NotifyTurnedOffAsync(ApplicationUser user)
        => SendAsync(user, "Two-factor sign-in is off for your BowlNEBA account",
            new TwoFactorTurnedOffEmail(websiteSettings.BaseUrl).ToHtmlBody());

    public Task NotifyRecoveryCodesReplacedAsync(ApplicationUser user)
        => SendAsync(user, "You have new BowlNEBA recovery codes",
            new RecoveryCodesReplacedEmail(websiteSettings.BaseUrl).ToHtmlBody());

    public Task NotifyRecoveryCodeUsedAsync(ApplicationUser user, int? codesLeft)
        => SendAsync(user, "A BowlNEBA recovery code was used",
            new RecoveryCodeUsedEmail(websiteSettings.BaseUrl, codesLeft).ToHtmlBody());

    public Task NotifyResetAsync(ApplicationUser user)
        => SendAsync(user, "Two-factor sign-in was reset on your BowlNEBA account",
            new TwoFactorResetEmail(websiteSettings.BaseUrl).ToHtmlBody());

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "The change is already committed, so a failed notice is logged and the request succeeds.")]
    private async Task SendAsync(ApplicationUser user, string subject, string htmlBody)
    {
        try
        {
            await emailSender.SendAsync(
                new EmailMessage { To = user.Email!, Subject = subject, HtmlBody = htmlBody }, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogTwoFactorNoticeFailed(exception, user.Id, subject);
        }
    }
}

internal static partial class TwoFactorNotifierLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to send the notice '{Subject}' to user {UserId}. The change itself succeeded.")]
    public static partial void LogTwoFactorNoticeFailed(
        this ILogger<TwoFactorNotifier> logger, Exception exception, Ulid userId, string subject);
}