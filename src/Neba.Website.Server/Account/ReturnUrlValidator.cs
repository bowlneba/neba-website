using Neba.Website.Server.Management;

namespace Neba.Website.Server.Account;

internal static class ReturnUrlValidator
{
    // Rejects protocol-relative ("//evil.com"), backslash-based ("\/evil.com"), and absolute URLs,
    // which would otherwise let a crafted `?ReturnUrl=` redirect a logged-in user off-site after login.
    // Leading "/\" is normalized to "//" by some browsers and treated as protocol-relative.
    // Browsers also drop tabs and line breaks from a URL, so "/<tab>/evil.com" becomes "//evil.com".
    public static string GetSafeReturnUrl(string? returnUrl)
    {
        return !string.IsNullOrWhiteSpace(returnUrl)
            && returnUrl.StartsWith('/', StringComparison.Ordinal)
            && !returnUrl.StartsWith("//", StringComparison.Ordinal)
            && !returnUrl.Contains('\\', StringComparison.Ordinal)
            && !returnUrl.Any(char.IsControl)
            ? returnUrl
            : "/";
    }

    // Where Cancel on the login page goes. An address that needs sign-in would send the person straight back to login.
    public static string GetCancelUrl(string? returnUrl)
    {
        var safeUrl = GetSafeReturnUrl(returnUrl);
        var pathEnd = safeUrl.IndexOfAny(['?', '#']);
        var path = new PathString(pathEnd < 0 ? safeUrl : safeUrl[..pathEnd]);

        return ManagementPortal.Contains(path) || path.StartsWithSegments("/account", StringComparison.OrdinalIgnoreCase)
            ? "/"
            : safeUrl;
    }
}