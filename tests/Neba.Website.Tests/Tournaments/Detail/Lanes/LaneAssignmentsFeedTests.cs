using System.Collections.Concurrent;
using System.Net;
using System.Threading.Channels;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.ListLaneAssignments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Detail.Lanes;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Detail.Lanes;

[UnitTest]
[Component("Website.Tournaments.Lanes")]
public sealed class LaneAssignmentsFeedTests : IDisposable
{
    private const string TournamentId = "01JX0000000000000000000001";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _timeProvider = new();
    private readonly FakeLogger<LaneAssignmentsFeed> _logger = new();
    private readonly FakeStreams _streams = new();
    private readonly ApiResponses _responses = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly ServiceProvider _provider;
    private readonly LaneAssignmentsFeed _feed;
    private Func<IApiResponse<LaneAssignmentsResponse>> _answer;
    private int _reads;
    private DateTimeOffset _lastReadAt;

    public LaneAssignmentsFeedTests()
    {
        _answer = () => _responses.Ok(LaneAssignmentsResponseFactory.Create());
        _api
            .Setup(api => api.ListLaneAssignmentsAsync(TournamentId, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                _lastReadAt = _timeProvider.GetUtcNow();
                Interlocked.Increment(ref _reads);
                return Task.FromResult(_answer());
            });

        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_api.Object)
            .AddSingleton<NavigationManager, StubNavigationManager>()
            .AddSingleton<IStopwatchProvider, StopwatchProvider>()
            .AddScoped<ApiExecutor>()
            .BuildServiceProvider();
        _feed = new LaneAssignmentsFeed(
            _streams,
            _provider.GetRequiredService<IServiceScopeFactory>(),
            _timeProvider,
            _logger);
    }

    private int Reads => Volatile.Read(ref _reads);

    public void Dispose()
    {
        _feed.Dispose();
        _provider.Dispose();
        _responses.Dispose();
    }

    [Fact(DisplayName = "Two open pages should cost one read")]
    public async Task Subscribe_ShouldReadOnce_WhenTwoPagesWatch()
    {
        // Arrange
        using var first = Page.Open(_feed);
        using var second = Page.Open(_feed);

        // Act
        (await WatchAsync()).Listen();
        await AdvanceUntilAsync(() => first.IsLive && second.IsLive);

        // Assert
        Reads.ShouldBe(1);
        second.Last!.Lanes!.Squads.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A change should be read once and reach both pages")]
    public async Task Subscribe_ShouldReadOnceAndTellBoth_WhenLanesChange()
    {
        // Arrange
        using var first = Page.Open(_feed);
        using var second = Page.Open(_feed);
        var watch = await LiveAsync(first);
        _answer = () => _responses.Ok(LaneAssignmentsResponseFactory.Create(squads: []));

        // Act
        watch.Change();
        await AdvanceUntilAsync(() => first.SquadCount == 0 && second.SquadCount == 0);

        // Assert
        Reads.ShouldBe(2);
    }

    [Fact(DisplayName = "Ten messages in a second should make two reads")]
    public async Task Subscribe_ShouldJoinMessages_WhenManyArriveTogether()
    {
        // Arrange
        using var page = Page.Open(_feed);
        var watch = await LiveAsync(page);
        _timeProvider.Advance(LaneAssignmentsFeed.BetweenReads);

        // Act
        watch.Change();
        await WaitUntilAsync(() => Reads == 2);

        for (var i = 0; i < 9; i++)
        {
            watch.Change();
        }

        await AdvanceUntilAsync(() => Reads == 3);
        await AdvanceAsync(TimeSpan.FromSeconds(5));

        // Assert
        Reads.ShouldBe(3);
    }

    [Fact(DisplayName = "Another kind should make no read, nor put off the 60-second check")]
    public async Task Subscribe_ShouldCheckAfter60Seconds_WhenOnlyOtherKindsArrive()
    {
        // Arrange
        using var page = Page.Open(_feed);
        var watch = await LiveAsync(page);
        var readAt = _lastReadAt;

        // Act
        await AdvanceUntilAsync(() =>
        {
            watch.Change("scores");
            return Reads == 2;
        });

        // Assert
        // One second of slack: the test's clock can move between the feed timing a read and making it.
        (_timeProvider.GetUtcNow() - readAt)
            .ShouldBeInRange(LaneAssignmentsFeed.CheckWhileUp - OneSecond, LaneAssignmentsFeed.CheckWhileUp + TimeSpan.FromSeconds(10));
    }

    [Fact(DisplayName = "While the stream is down the list should be read every 15 seconds")]
    public async Task Subscribe_ShouldCheckAfter15Seconds_WhenStreamIsDown()
    {
        // Arrange
        using var page = Page.Open(_feed);
        var watch = await LiveAsync(page);
        var readAt = _lastReadAt;

        // Act
        watch.Down();
        await AdvanceUntilAsync(() => Reads == 2);

        // Assert
        (_timeProvider.GetUtcNow() - readAt)
            .ShouldBeInRange(LaneAssignmentsFeed.CheckWhileDown - OneSecond, LaneAssignmentsFeed.CheckWhileDown + TimeSpan.FromSeconds(10));
        page.Last!.State.ShouldBe(LiveState.Reconnecting);
    }

    [Fact(DisplayName = "The list should be read even when the stream never opens")]
    public async Task Subscribe_ShouldRead_WhenStreamNeverOpens()
    {
        // Arrange
        using var page = Page.Open(_feed);

        // Act
        await AdvanceUntilAsync(() => page.Last?.Lanes is not null);

        // Assert
        page.Last!.State.ShouldBe(LiveState.Reconnecting);
    }

    [Fact(DisplayName = "A stream that fails every 15 seconds should not stop the reads")]
    public async Task Subscribe_ShouldKeepReading_WhenStreamKeepsFailing()
    {
        // Arrange
        using var page = Page.Open(_feed);
        var watch = await LiveAsync(page);

        // Act
        for (var second = 1; second <= 60; second++)
        {
            if (second % 15 == 0)
            {
                watch.Down();
            }

            await AdvanceAsync(OneSecond);
        }

        // Assert
        Reads.ShouldBeGreaterThanOrEqualTo(3);
    }

    [Fact(DisplayName = "A page should say Reconnecting, then Off after five minutes, then Live again")]
    public async Task Subscribe_ShouldGoOffThenRecover_WhenReadsFail()
    {
        // Arrange
        using var page = Page.Open(_feed);
        var watch = await LiveAsync(page);
        var lastReadAt = page.Last!.LastReadAt;
        _answer = () => _responses.Failed<LaneAssignmentsResponse>(HttpStatusCode.InternalServerError);

        // Act
        watch.Down();
        await AdvanceUntilAsync(() => page.Last.State == LiveState.Reconnecting);
        await AdvanceUntilAsync(() => page.Last.State == LiveState.Off, TimeSpan.FromSeconds(5));
        var off = page.Last;
        _answer = () => _responses.Ok(LaneAssignmentsResponseFactory.Create());
        watch.Listen();
        await AdvanceUntilAsync(() => page.IsLive);

        // Assert
        off.Lanes.ShouldNotBeNull();
        off.LastReadAt.ShouldBe(lastReadAt);
        page.Last.LastReadAt.ShouldNotBeNull().ShouldBeGreaterThan(lastReadAt.ShouldNotBeNull());
    }

    [Fact(DisplayName = "The feed should stop 30 seconds after the last page leaves")]
    public async Task Dispose_ShouldStopWatching_WhenNoPageComesBack()
    {
        // Arrange
        var page = Page.Open(_feed);
        var watch = await LiveAsync(page);
        var leftAt = _timeProvider.GetUtcNow();

        // Act
        page.Dispose();
        await AdvanceUntilAsync(() => watch.IsDisposed);

        // Assert
        (_timeProvider.GetUtcNow() - leftAt).ShouldBeGreaterThanOrEqualTo(LaneAssignmentsFeed.KeepAfterLastPage);
    }

    [Fact(DisplayName = "A page that comes back in time should keep the feed going")]
    public async Task Dispose_ShouldKeepWatching_WhenAPageComesBack()
    {
        // Arrange
        var page = Page.Open(_feed);
        var watch = await LiveAsync(page);
        page.Dispose();

        // Act
        using var next = Page.Open(_feed);
        await AdvanceAsync(LaneAssignmentsFeed.KeepAfterLastPage + TimeSpan.FromSeconds(10));

        // Assert
        watch.IsDisposed.ShouldBeFalse();
        next.Current.Lanes.ShouldNotBeNull();
        _streams.Watches.Count.ShouldBe(1);
    }

    [Theory(DisplayName = "A tournament that ends or is gone should stop the feed, and a later page read again")]
    [InlineData(false, TestDisplayName = "Ended")]
    [InlineData(true, TestDisplayName = "Deleted")]
    public async Task Subscribe_ShouldStop_WhenTournamentHasEnded(bool deleted)
    {
        // Arrange
        _answer = deleted
            ? () => _responses.Failed<LaneAssignmentsResponse>(HttpStatusCode.NotFound)
            : () => _responses.Ok(LaneAssignmentsResponseFactory.Create(hasEnded: true, squads: []));
        using var page = Page.Open(_feed);

        // Act
        (await WatchAsync()).Listen();
        await AdvanceUntilAsync(() => _streams.Watches[0].IsDisposed);
        using var later = Page.Open(_feed);
        await WaitUntilAsync(() => _streams.Watches.Count == 2);

        // Assert
        page.Last!.Lanes!.HasEnded.ShouldBeTrue();
        later.Current.Lanes.ShouldBeNull();
    }

    [Fact(DisplayName = "One page that fails should not stop the others")]
    public async Task Subscribe_ShouldTellTheOthers_WhenOnePageThrows()
    {
        // Arrange
        using var broken = _feed.Subscribe(TournamentId, _ => throw new InvalidOperationException("This page is broken."));
        using var page = Page.Open(_feed);

        // Act
        (await WatchAsync()).Listen();
        await AdvanceUntilAsync(() => page.IsLive);

        // Assert
        page.Last!.Lanes.ShouldNotBeNull();
        ShouldHaveLogged(LogLevel.Error, "An open page could not take a lane update");
    }

    [Fact(DisplayName = "A read that throws should be logged and tried again")]
    public async Task Subscribe_ShouldLogAndReadAgain_WhenAReadThrows()
    {
        // Arrange
        // An answer the API client accepts but the feed cannot turn into a list.
        var answer = _answer;
#nullable disable
        _answer = () => _responses.Ok(LaneAssignmentsResponseFactory.Create() with { Squads = null });
#nullable enable
        using var page = Page.Open(_feed);
        (await WatchAsync()).Listen();
        await AdvanceUntilAsync(() => page.Last is not null);
        var afterFailure = page.Last!;

        // Act
        _answer = answer;
        await AdvanceUntilAsync(() => page.IsLive);

        // Assert
        afterFailure.State.ShouldBe(LiveState.Reconnecting);
        afterFailure.Lanes.ShouldBeNull();
        ShouldHaveLogged(LogLevel.Warning, "Lane assignments for tournament");
    }

    [Fact(DisplayName = "A feed that dies should tell its pages updates are off, and a later page should start another")]
    public async Task Subscribe_ShouldSayOff_WhenTheFeedStops()
    {
        // Arrange
        using var page = Page.Open(_feed);
        var watch = await LiveAsync(page);

        // Act
        watch.Fail();
        await AdvanceUntilAsync(() => page.Last!.State == LiveState.Off);
        using var later = Page.Open(_feed);
        await WaitUntilAsync(() => _streams.Watches.Count == 2);

        // Assert
        page.Last!.Lanes.ShouldNotBeNull();
        later.Current.State.ShouldBe(LiveState.Connecting);
        ShouldHaveLogged(LogLevel.Error, "Lane updates for tournament");
    }

    [Fact(DisplayName = "A second departure should get its own full 30 seconds")]
    public async Task Dispose_ShouldWaitAfresh_WhenAPageComesAndGoesAgain()
    {
        // Arrange
        var page = Page.Open(_feed);
        var watch = await LiveAsync(page);
        page.Dispose();
        await AdvanceAsync(TimeSpan.FromSeconds(20));
        var next = Page.Open(_feed);
        next.Dispose();
        var leftAt = _timeProvider.GetUtcNow();

        // Act
        await AdvanceUntilAsync(() => watch.IsDisposed);

        // Assert
        (_timeProvider.GetUtcNow() - leftAt).ShouldBeGreaterThanOrEqualTo(LaneAssignmentsFeed.KeepAfterLastPage);
    }

    private void ShouldHaveLogged(LogLevel level, string start)
        => _logger.Collector.GetSnapshot()
            .ShouldContain(record => record.Level == level
                && record.Message.StartsWith(start, StringComparison.Ordinal));

    private async Task<FakeWatch> WatchAsync()
    {
        await WaitUntilAsync(() => _streams.Watches.Count > 0);

        return _streams.Watches[0];
    }

    private async Task<FakeWatch> LiveAsync(Page page)
    {
        var watch = await WatchAsync();
        watch.Listen();
        await AdvanceUntilAsync(() => page.IsLive);

        return watch;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(Patience);

        while (!condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), timeout.Token);
        }
    }

    // The feed's timers are set on another thread, so time moves a step at a time until it acts.
    private async Task AdvanceUntilAsync(Func<bool> condition, TimeSpan? step = null)
    {
        using var timeout = new CancellationTokenSource(Patience);

        while (!condition())
        {
            _timeProvider.Advance(step ?? OneSecond);
            await Task.Delay(TimeSpan.FromMilliseconds(20), timeout.Token);
        }
    }

    private async Task AdvanceAsync(TimeSpan duration)
    {
        var until = _timeProvider.GetUtcNow() + duration;
        await AdvanceUntilAsync(() => _timeProvider.GetUtcNow() >= until);
    }

    private sealed class Page : IDisposable
    {
        private readonly ConcurrentQueue<LaneAssignmentsSnapshot> _snapshots = new();
        private ILaneAssignmentsSubscription _subscription = null!;

        public LaneAssignmentsSnapshot Current => _subscription.Current;

        public LaneAssignmentsSnapshot? Last => _snapshots.LastOrDefault();

        public bool IsLive => Last is { State: LiveState.Live, Lanes: not null };

        public int? SquadCount => Last?.Lanes?.Squads.Count;

        public static Page Open(LaneAssignmentsFeed feed)
        {
            var page = new Page();
            page._subscription = feed.Subscribe(TournamentId, page._snapshots.Enqueue);

            return page;
        }

        public void Dispose() => _subscription.Dispose();
    }

    private sealed class FakeStreams : ITournamentChangeStreams
    {
        private readonly ConcurrentQueue<FakeWatch> _watches = new();

        public IReadOnlyList<FakeWatch> Watches => [.. _watches];

        public ITournamentChangeWatch Watch(string tournamentId)
        {
            var watch = new FakeWatch();
            _watches.Enqueue(watch);

            return watch;
        }
    }

    private sealed class FakeWatch : ITournamentChangeWatch
    {
        private readonly Channel<ChangeSignal> _signals = Channel.CreateUnbounded<ChangeSignal>();
        private volatile bool _isDisposed;

        public ChannelReader<ChangeSignal> Signals => _signals.Reader;

        public bool IsDisposed => _isDisposed;

        public void Listen() => _signals.Writer.TryWrite(new ChangeSignal(ChangeSignalType.Listening));

        public void Change(string kind = "lanes") => _signals.Writer.TryWrite(new ChangeSignal(ChangeSignalType.Changed, kind));

        public void Down() => _signals.Writer.TryWrite(new ChangeSignal(ChangeSignalType.Down));

        public void Fail() => _signals.Writer.TryComplete(new InvalidOperationException("The stream's channel broke."));

        public void Dispose() => _isDisposed = true;
    }
}