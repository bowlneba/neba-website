using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.LiveUpdates;

[UnitTest]
[Component("Website.LiveUpdates")]
public sealed class TournamentChangeStreamsTests : IDisposable
{
    private const string TournamentId = "01JX0000000000000000000001";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly FakeTimeProvider _timeProvider = new();
    private readonly FakeTournamentChangeSource _source = new();
    private readonly FakeLogger<TournamentChangeStreams> _logger = new();
    private readonly TournamentChangeStreams _streams;

    public TournamentChangeStreamsTests()
        => _streams = new TournamentChangeStreams(_source, _timeProvider, _logger);

    public void Dispose() => _streams.Dispose();

    [Fact(DisplayName = "Two watches on one tournament should share one stream")]
    public async Task Watch_ShouldShareOneStream_WhenWatchedTwice()
    {
        // Arrange
        using var first = _streams.Watch(TournamentId);
        using var second = _streams.Watch(TournamentId);
        var stream = await OpenedAsync(1);

        // Act
        stream.Listen();
        stream.Change();

        // Assert
        (await NextAsync(first)).Type.ShouldBe(ChangeSignalType.Listening);
        (await NextAsync(first)).ShouldBe(new ChangeSignal(ChangeSignalType.Changed, TournamentChangeKinds.Lanes));
        (await NextAsync(second)).Type.ShouldBe(ChangeSignalType.Listening);
        (await NextAsync(second)).Type.ShouldBe(ChangeSignalType.Changed);
        _source.Opened.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A watch that joins late should hear that the stream is open")]
    public async Task Watch_ShouldHearListeningAtOnce_WhenJoiningLate()
    {
        // Arrange
        using var first = _streams.Watch(TournamentId);
        (await OpenedAsync(1)).Listen();
        await NextAsync(first);

        // Act
        using var late = _streams.Watch(TournamentId);

        // Assert
        late.Signals.TryRead(out var signal).ShouldBeTrue();
        signal.Type.ShouldBe(ChangeSignalType.Listening);
    }

    [Fact(DisplayName = "A stream that ends after its normal life should be followed at once, with nothing down")]
    public async Task Watch_ShouldOpenTheNextStreamAtOnce_WhenAStreamEndsNormally()
    {
        // Arrange
        using var watch = _streams.Watch(TournamentId);
        var stream = await OpenedAsync(1);
        stream.Listen();
        await NextAsync(watch);
        _timeProvider.Advance(TournamentChangeStreams.ShortestNormalLife);

        // Act
        stream.End();
        (await OpenedAsync(2)).Listen();

        // Assert
        (await NextAsync(watch)).Type.ShouldBe(ChangeSignalType.Listening);
    }

    [Theory(DisplayName = "A stream that drops or ends too soon should say Down and try again after 15 seconds")]
    [InlineData(true, TestDisplayName = "Dropped")]
    [InlineData(false, TestDisplayName = "Ended at once")]
    public async Task Watch_ShouldSayDownAndRetry_WhenTheStreamFails(bool drops)
    {
        // Arrange
        using var watch = _streams.Watch(TournamentId);
        var stream = await OpenedAsync(1);
        stream.Listen();
        await NextAsync(watch);

        // Act
        if (drops)
        {
            stream.Fail();
        }
        else
        {
            stream.End();
        }

        var signal = await NextAsync(watch);
        var downAt = _timeProvider.GetUtcNow();
        await AdvanceUntilAsync(() => _source.Opened.Count == 2);

        // Assert
        signal.Type.ShouldBe(ChangeSignalType.Down);
        (_timeProvider.GetUtcNow() - downAt).ShouldBeGreaterThanOrEqualTo(TournamentChangeStreams.RetryDelay);

        // A stream that only ended early threw nothing, so there is nothing to report.
        _logger.Collector.GetSnapshot().Count(record => record.Level == LogLevel.Warning
                && record.Message.StartsWith("The live update stream for tournament", StringComparison.Ordinal))
            .ShouldBe(drops ? 1 : 0);
    }

    [Fact(DisplayName = "A minute of silence should count as a dead link")]
    public async Task Watch_ShouldSayDown_WhenTheStreamGoesSilent()
    {
        // Arrange
        using var watch = _streams.Watch(TournamentId);
        (await OpenedAsync(1)).Listen();
        await NextAsync(watch);
        var heardAt = _timeProvider.GetUtcNow();

        // Act
        await AdvanceUntilAsync(() => watch.Signals.TryPeek(out _));
        var signal = await NextAsync(watch);

        // Assert
        signal.Type.ShouldBe(ChangeSignalType.Down);
        (_timeProvider.GetUtcNow() - heardAt).ShouldBeGreaterThanOrEqualTo(TournamentChangeStreams.SilenceTimeout);
    }

    [Fact(DisplayName = "An event it does not know should be ignored")]
    public async Task Watch_ShouldIgnoreTheEvent_WhenItIsUnknown()
    {
        // Arrange
        using var watch = _streams.Watch(TournamentId);
        var stream = await OpenedAsync(1);

        // Act
        stream.Send("something-new");
        stream.Send(TournamentStreamEvents.Heartbeat);
        stream.Change();

        // Assert
        (await NextAsync(watch)).Type.ShouldBe(ChangeSignalType.Changed);
    }

    [Fact(DisplayName = "The stream should stop when the last watch leaves, and not before")]
    public async Task Dispose_ShouldStopTheStream_WhenTheLastWatchLeaves()
    {
        // Arrange
        var first = _streams.Watch(TournamentId);
        var second = _streams.Watch(TournamentId);
        var stream = await OpenedAsync(1);

        // Act
        first.Dispose();
        var stoppedAfterFirst = stream.Token.IsCancellationRequested;
        second.Dispose();
        await WaitUntilAsync(() => stream.Token.IsCancellationRequested);

        // Assert
        stoppedAfterFirst.ShouldBeFalse();
        stream.Token.IsCancellationRequested.ShouldBeTrue();
    }

    private async Task<FakeTournamentChangeSource.Stream> OpenedAsync(int count)
    {
        await WaitUntilAsync(() => _source.Opened.Count >= count);

        return _source.Opened[count - 1];
    }

    private static async Task<ChangeSignal> NextAsync(ITournamentChangeWatch watch)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Patience);

        return await watch.Signals.ReadAsync(timeout.Token);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(Patience);

        while (!condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), timeout.Token);
        }
    }

    // The reader's timers are set on another thread, so time moves a second at a time until it acts.
    private async Task AdvanceUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(Patience);

        while (!condition())
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(TimeSpan.FromMilliseconds(20), timeout.Token);
        }
    }
}