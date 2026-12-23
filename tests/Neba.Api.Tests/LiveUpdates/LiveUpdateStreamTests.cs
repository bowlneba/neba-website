using System.Threading.Channels;

using FastEndpoints;

using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.LiveUpdates;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.LiveUpdates;

namespace Neba.Api.Tests.LiveUpdates;

[UnitTest]
[Component("LiveUpdates")]
public sealed class LiveUpdateStreamTests
{
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly Channel<string> _kinds = Channel.CreateUnbounded<string>();

    [Fact(DisplayName = "A stream should say it is listening before anything else")]
    public async Task ReadAsync_ShouldSendListeningFirst()
    {
        // Arrange
        await using var stream = Open(TestContext.Current.CancellationToken);

        // Act
        var hasItem = await stream.MoveNextAsync();

        // Assert
        hasItem.ShouldBeTrue();
        stream.Current.EventName.ShouldBe(TournamentStreamEvents.Listening);
    }

    [Fact(DisplayName = "A message should be sent as a change with its kind")]
    public async Task ReadAsync_ShouldSendChangedWithKind_WhenAMessageArrives()
    {
        // Arrange
        await using var stream = Open(TestContext.Current.CancellationToken);
        await stream.MoveNextAsync();

        // Act
        _kinds.Writer.TryWrite(LiveUpdateFactory.ValidKind);
        await stream.MoveNextAsync();

        // Assert
        stream.Current.EventName.ShouldBe(TournamentStreamEvents.Changed);
        stream.Current.Data.ShouldBeOfType<TournamentChangedEvent>().Kind.ShouldBe(TournamentChangeKinds.Lanes);
    }

    [Fact(DisplayName = "A quiet stream should send a heartbeat after 25 seconds")]
    public async Task ReadAsync_ShouldSendHeartbeat_WhenQuiet()
    {
        // Arrange
        await using var stream = Open(TestContext.Current.CancellationToken);
        await stream.MoveNextAsync();
        var next = stream.MoveNextAsync();

        // Act
        _timeProvider.Advance(LiveUpdateStream.HeartbeatInterval);
        await next;

        // Assert
        stream.Current.EventName.ShouldBe(TournamentStreamEvents.Heartbeat);
    }

    [Fact(DisplayName = "A stream should end itself after 200 seconds")]
    public async Task ReadAsync_ShouldEnd_WhenItReachesItsMaxAge()
    {
        // Arrange
        await using var stream = Open(TestContext.Current.CancellationToken);
        await stream.MoveNextAsync();

        // Act
        var heartbeats = 0;
        while (true)
        {
            var next = stream.MoveNextAsync();
            _timeProvider.Advance(LiveUpdateStream.HeartbeatInterval);

            if (!await next)
            {
                break;
            }

            heartbeats++;
        }

        // Assert
        heartbeats.ShouldBe((int)(LiveUpdateStream.MaxAge / LiveUpdateStream.HeartbeatInterval));
    }

    [Fact(DisplayName = "A cancelled stream should stop")]
    public async Task ReadAsync_ShouldThrow_WhenCancelled()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        await using var stream = Open(cancellation.Token);
        await stream.MoveNextAsync();
        var next = stream.MoveNextAsync();

        // Act
        await cancellation.CancelAsync();

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(async () => await next);
    }

    [Fact(DisplayName = "A stream should end when its subscription is disposed")]
    public async Task ReadAsync_ShouldEnd_WhenTheSubscriptionIsDisposed()
    {
        // Arrange
        await using var stream = Open(TestContext.Current.CancellationToken);
        await stream.MoveNextAsync();
        var next = stream.MoveNextAsync();

        // Act
        _kinds.Writer.Complete();

        // Assert
        (await next).ShouldBeFalse();
    }

    private IAsyncEnumerator<StreamItem> Open(CancellationToken ct)
        => LiveUpdateStream.ReadAsync(_kinds.Reader, _timeProvider, ct).GetAsyncEnumerator(ct);
}
