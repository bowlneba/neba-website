using System.Collections.Concurrent;

using Microsoft.Extensions.Time.Testing;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.LiveUpdates;

[UnitTest]
[Component("Website.LiveUpdates")]
public sealed class LiveReaderTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly FakeTimeProvider _timeProvider = new();
    private readonly FakeWatch _watch = new();
    private readonly ConcurrentQueue<LiveState> _states = new();
    private readonly CancellationTokenSource _stop = new();
    private volatile LiveReadResult _answer = LiveReadResult.Worked;
    private int _reads;

    private int Reads => Volatile.Read(ref _reads);

    private LiveState? LastState => _states.IsEmpty ? null : _states.Last();

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        _watch.Dispose();
    }

    [Fact(DisplayName = "A finished read should be published once and end the run")]
    public async Task RunAsync_ShouldPublishOnceAndStop_WhenReadIsFinished()
    {
        // Arrange
        _answer = LiveReadResult.Finished;
        _watch.Listen();

        // Act
        var run = RunAsync();
        await run.WaitAsync(Patience, TestContext.Current.CancellationToken);

        // Assert
        Reads.ShouldBe(1);
        _states.ShouldBe([LiveState.Live]);
    }

    [Fact(DisplayName = "A change of another kind should make no read")]
    public async Task RunAsync_ShouldNotRead_WhenAnotherKindChanges()
    {
        // Arrange
        _watch.Listen();
        _ = RunAsync();
        await WaitUntilAsync(() => LastState == LiveState.Live);
        _timeProvider.Advance(LiveReader.BetweenReads);
        var published = _states.Count;

        // Act
        _watch.Change("scores");
        await WaitUntilAsync(() => _states.Count > published);

        // Assert
        Reads.ShouldBe(1);
    }

    [Fact(DisplayName = "A failed read should say Reconnecting")]
    public async Task RunAsync_ShouldSayReconnecting_WhenAReadFails()
    {
        // Arrange
        _answer = LiveReadResult.Failed;
        _watch.Listen();

        // Act
        _ = RunAsync();
        await WaitUntilAsync(() => LastState is not null);

        // Assert
        LastState.ShouldBe(LiveState.Reconnecting);
    }

    [Fact(DisplayName = "A good read after Off should say Live")]
    public async Task RunAsync_ShouldSayLive_WhenAReadWorksAfterOff()
    {
        // Arrange
        _answer = LiveReadResult.Failed;
        _watch.Listen();
        _ = RunAsync();
        await AdvanceUntilAsync(() => LastState == LiveState.Off);

        // Act
        _answer = LiveReadResult.Worked;
        await AdvanceUntilAsync(() => LastState == LiveState.Live);

        // Assert
        LastState.ShouldBe(LiveState.Live);
    }

    [Fact(DisplayName = "Stopping should end the run with a cancellation")]
    public async Task RunAsync_ShouldThrow_WhenStopped()
    {
        // Arrange
        _watch.Listen();
        var run = RunAsync();
        await WaitUntilAsync(() => LastState is not null);

        // Act
        await _stop.CancelAsync();

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(
            () => run.WaitAsync(Patience, TestContext.Current.CancellationToken));
    }

    private Task RunAsync()
        => new LiveReader(_watch, _timeProvider).RunAsync(
            _ =>
            {
                Interlocked.Increment(ref _reads);
                return Task.FromResult(_answer);
            },
            _states.Enqueue,
            _stop.Token);

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(Patience);

        while (!condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), timeout.Token);
        }
    }

    // The reader's timers are set on another thread, so time moves a step at a time until it acts.
    private async Task AdvanceUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(Patience);

        while (!condition())
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));
            await Task.Delay(TimeSpan.FromMilliseconds(10), timeout.Token);
        }
    }
}
