using ErrorOr;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.WaitingWorkLoader")]
public sealed class WaitingWorkLoaderTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly FakeLogger<WaitingWorkLoader> _logger = new();

    private WaitingWorkLoader Loader => new(_time, _logger);

    [Fact(DisplayName = "Should keep the lines that have something waiting")]
    public async Task LoadAsync_ShouldKeepLines_WhenTheyHaveWork()
    {
        // Arrange
        var waiting = WaitingWorkFactory.Create(count: 3);
        var group = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateSource(lines: [waiting, WaitingWorkFactory.Create(count: 0)]));

        // Act
        await Loader.LoadAsync(group, TestContext.Current.CancellationToken);

        // Assert
        group.Status.ShouldBe(WaitingWorkStatus.Loaded);
        group.Lines.ShouldBe([waiting]);
    }

    [Fact(DisplayName = "Should mark the group failed when the source returns an error, and log its code only")]
    public async Task LoadAsync_ShouldMarkFailed_WhenSourceReturnsError()
    {
        // Arrange
        var group = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateSource(
            answer: _ => Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(Error.Failure("Addresses.Http", "Secret detail"))));

        // Act
        await Loader.LoadAsync(group, TestContext.Current.CancellationToken);

        // Assert
        group.Status.ShouldBe(WaitingWorkStatus.Failed);
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Warning);
        _logger.LatestRecord.Message.ShouldContain("Addresses.Http");
        _logger.LatestRecord.Message.ShouldNotContain("Secret detail");
    }

    [Fact(DisplayName = "Should mark the group failed and log the exception when the source throws")]
    public async Task LoadAsync_ShouldMarkFailed_WhenSourceThrows()
    {
        // Arrange
        var exception = new InvalidOperationException("boom");
        var group = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateSource(answer: _ => throw exception));

        // Act
        await Loader.LoadAsync(group, TestContext.Current.CancellationToken);

        // Assert
        group.Status.ShouldBe(WaitingWorkStatus.Failed);
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Error);
        _logger.LatestRecord.Exception.ShouldBe(exception);
    }

    [Fact(DisplayName = "Should give up after ten seconds, even on a source that ignores the token")]
    public async Task LoadAsync_ShouldGiveUp_WhenSourceIsTooSlow()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);
        var group = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateGatedSource(gate));

        // Act
        var loading = Loader.LoadAsync(group, TestContext.Current.CancellationToken);
        _time.Advance(TimeSpan.FromSeconds(9));
        var statusBeforeLimit = group.Status;
        _time.Advance(TimeSpan.FromSeconds(1));
        await loading;

        // Assert
        statusBeforeLimit.ShouldBe(WaitingWorkStatus.Loading);
        group.Status.ShouldBe(WaitingWorkStatus.Failed);
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Warning);
    }

    [Fact(DisplayName = "Should not ask the next source while one it gave up on is still running")]
    public async Task LoadAsync_ShouldWaitItsTurn_WhenAbandonedSourceStillRuns()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);
        var askedNext = false;
        var loader = Loader;
        var slow = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateGatedSource(gate));
        var next = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateSource(answer: _ =>
        {
            askedNext = true;
            return Task.FromResult<ErrorOr<IReadOnlyCollection<WaitingWork>>>(new[] { WaitingWorkFactory.Create() });
        }));
        var abandoned = loader.LoadAsync(slow, TestContext.Current.CancellationToken);
        _time.Advance(WaitingWorkLoader.Limit);
        await abandoned;

        // Act
        var loading = loader.LoadAsync(next, TestContext.Current.CancellationToken);
        var askedWhileSlowRan = askedNext;
        gate.Release();
        await loading;

        // Assert
        askedWhileSlowRan.ShouldBeFalse();
        next.Status.ShouldBe(WaitingWorkStatus.Loaded);
    }

    [Fact(DisplayName = "Should give up on its turn when a source it gave up on never ends")]
    public async Task LoadAsync_ShouldFail_WhenTurnNeverComes()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);
        var loader = Loader;
        var stuck = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateGatedSource(gate));
        var next = WaitingWorkGroupFactory.CreateUnasked();
        var abandoned = loader.LoadAsync(stuck, TestContext.Current.CancellationToken);
        _time.Advance(WaitingWorkLoader.Limit);
        await abandoned;

        // Act
        var loading = loader.LoadAsync(next, TestContext.Current.CancellationToken);
        _time.Advance(WaitingWorkLoader.Limit);
        await loading;

        // Assert
        next.Status.ShouldBe(WaitingWorkStatus.Failed);
    }

    [Fact(DisplayName = "Should pass cancellation on when the person leaves the page")]
    public async Task LoadAsync_ShouldThrow_WhenCallerCancels()
    {
        // Arrange
        using var left = new CancellationTokenSource();
        using var gate = new SemaphoreSlim(0);
        var group = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateGatedSource(gate));

        // Act
        var load = async () =>
        {
            var loading = Loader.LoadAsync(group, left.Token);
            await left.CancelAsync();
            await loading;
        };

        // Assert
        await load.ShouldThrowAsync<OperationCanceledException>();
        _logger.Collector.Count.ShouldBe(0);
    }

    [Fact(DisplayName = "Should clear the old lines while it asks again")]
    public async Task LoadAsync_ShouldClearOldLines_WhenAskingAgain()
    {
        // Arrange
        using var gate = new SemaphoreSlim(0);
        var group = WaitingWorkGroupFactory.CreateUnasked(WaitingWorkGroupFactory.CreateGatedSource(gate, lines: []));
        group.MarkLoaded([WaitingWorkFactory.Create()]);

        // Act
        var loading = Loader.LoadAsync(group, TestContext.Current.CancellationToken);
        var linesWhileLoading = group.Lines;
        gate.Release();
        await loading;

        // Assert
        linesWhileLoading.ShouldBeEmpty();
        group.Status.ShouldBe(WaitingWorkStatus.Loaded);
    }
}