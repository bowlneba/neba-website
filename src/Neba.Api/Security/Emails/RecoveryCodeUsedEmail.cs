using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class RecoveryCodeUsedEmail(string websiteBaseUrl, int? codesLeft)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        var settingsLink = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/two-factor");
        var remaining = codesLeft is { } count ? $"Recovery codes left: {count}. " : string.Empty;
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">A recovery code was used</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              One of the recovery codes for your BowlNEBA account was just used. {remaining}<a href="{settingsLink}" style="color:#1a3a6e;">Review two-factor sign-in</a>.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If this was not you, <a href="{link}" style="color:#1a3a6e;">reset your password</a> right away and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}