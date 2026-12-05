using Neba.Website.Server.Services;

namespace Neba.Website.Server.Account.Session;

/// <summary>
/// Switches a circuit and its browser cookie to a token pair an API call returned, after that call revoked the
/// old refresh token.
/// </summary>
internal sealed class SessionReplacement(SessionTokenCache cache, ISessionCookieSync cookieSync)
{
    /// <summary>Uses <paramref name="tokens"/> from now on. Returns false when the cookie couldn't be rewritten.</summary>
    public async Task<bool> ReplaceAsync(SessionTokens tokens)
    {
        // Same order as BearerTokenHandler after a silent refresh: cache first, then the cookie, both under the
        // refresh lock so a refresh in this circuit cannot run between them. Not cancellable: the old pair is
        // already dead.
        await cache.RefreshLock.WaitAsync(CancellationToken.None);

        try
        {
            cache.Set(tokens);
            return await cookieSync.PersistAsync(tokens, CancellationToken.None);
        }
        finally
        {
            cache.RefreshLock.Release();
        }
    }
}