using System.Net;

using Neba.Api.Email;

namespace Neba.Api.Security.Emails;

internal sealed class RecoveryCodesReplacedEmail(string websiteBaseUrl)
{
    public string ToHtmlBody()
    {
        var link = WebUtility.HtmlEncode($"{websiteBaseUrl}/account/forgot-password");
        return EmailLayout.Wrap($"""
            <h1 style="margin:0 0 20px;font-size:22px;color:#1a3a6e;font-weight:700;">You have new recovery codes</h1>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              New recovery codes were created for your BowlNEBA account. The old ones no longer work.
            </p>
            <p style="margin:0 0 18px;font-size:15px;line-height:1.65;color:#444;">
              If this was not you, <a href="{link}" style="color:#1a3a6e;">reset your password</a> right away and contact BowlNEBA support (website@bowlneba.com).
            </p>
            """, websiteBaseUrl);
    }
}