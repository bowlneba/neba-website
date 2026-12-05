using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class TwoFactorResetEmail(string websiteBaseUrl)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">Two-factor sign-in was reset</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              BowlNEBA staff reset two-factor sign-in on your account and signed you out. Sign in with your password, then turn it on again.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If you did not ask for this, <a href="{link}" style="color:#1a3a6e;">reset your password</a> and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}