using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class TwoFactorTurnedOnEmail(string websiteBaseUrl)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">Two-factor sign-in is on</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              Your BowlNEBA account now asks for a code from your authenticator app when you sign in.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If this was not you, <a href="{link}" style="color:#1a3a6e;">reset your password</a> right away and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}