using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Account.Session;

[UnitTest]
[Component("Website.Account.Session.SessionReplacement")]
public sealed class SessionReplacementTests
{
    private static readonly SessionTokens NewTokens = new("user-123", "dana@bowlneba.com", "new-access", "new-refresh");

    private readonly Mock<ISessionCookieSync> _cookieSync = new(MockBehavior.Strict);
    private readonly SessionTokenCache _cache = new();

    [Fact(DisplayName = "Should switch the circuit to the new pair before writing the cookie")]
    public async Task ReplaceAsync_ShouldSetCacheThenPersist()
    {
        // Arrange
        string? cachedWhenPersisted = null;
        _cookieSync
            .Setup(sync => sync.PersistAsync(NewTokens, CancellationToken.None))
            .Callback(() => cachedWhenPersisted = _cache.AccessToken)
            .ReturnsAsync(true);
        var sut = new SessionReplacement(_cache, _cookieSync.Object);

        // Act
        var persisted = await sut.ReplaceAsync(NewTokens);

        // Assert
        persisted.ShouldBeTrue();
        cachedWhenPersisted.ShouldBe(NewTokens.AccessToken);
        _cache.RefreshToken.ShouldBe(NewTokens.RefreshToken);
        _cache.RefreshLock.CurrentCount.ShouldBe(1);
    }

    [Fact(DisplayName = "Should keep the new pair in the circuit when the cookie can't be written")]
    public async Task ReplaceAsync_ShouldKeepNewCache_WhenPersistFails()
    {
        // Arrange
        _cookieSync.Setup(sync => sync.PersistAsync(NewTokens, CancellationToken.None)).ReturnsAsync(false);
        var sut = new SessionReplacement(_cache, _cookieSync.Object);

        // Act
        var persisted = await sut.ReplaceAsync(NewTokens);

        // Assert
        persisted.ShouldBeFalse();
        _cache.AccessToken.ShouldBe(NewTokens.AccessToken);
        _cache.RefreshLock.CurrentCount.ShouldBe(1);
    }

    [Fact(DisplayName = "Should wait for a refresh in progress before replacing the pair")]
    public async Task ReplaceAsync_ShouldWaitForRefreshLock()
    {
        // Arrange
        _cookieSync.Setup(sync => sync.PersistAsync(NewTokens, CancellationToken.None)).ReturnsAsync(true);
        var sut = new SessionReplacement(_cache, _cookieSync.Object);
        await _cache.RefreshLock.WaitAsync(TestContext.Current.CancellationToken);

        // Act
        var replacement = sut.ReplaceAsync(NewTokens);
        var finishedWhileLocked = replacement.IsCompleted;
        var cachedWhileLocked = _cache.AccessToken;
        _cache.RefreshLock.Release();
        await replacement;

        // Assert
        finishedWhileLocked.ShouldBeFalse();
        cachedWhileLocked.ShouldBeNull();
        _cache.AccessToken.ShouldBe(NewTokens.AccessToken);
    }
}