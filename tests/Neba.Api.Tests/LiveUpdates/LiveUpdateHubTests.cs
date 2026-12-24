using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.LiveUpdates;

namespace Neba.Api.Tests.LiveUpdates;

[UnitTest]
[Component("LiveUpdates")]
public sealed class LiveUpdateHubTests
{
    private const string Address = "10.0.0.1";

    [Fact(DisplayName = "A message should reach only the streams for its tournament")]
    public void Publish_ShouldReachOnlyThatTournament_WhenOthersAreWatched()
    {
        // Arrange
        var hub = new LiveUpdateHub();
        var watched = TournamentId.New();
        using var listening = hub.Subscribe(watched, Address)!;
        using var other = hub.Subscribe(TournamentId.New(), Address)!;

        // Act
        hub.Publish(LiveUpdateFactory.Create(tournamentId: watched));

        // Assert
        listening.Kinds.TryRead(out var kind).ShouldBeTrue();
        kind.ShouldBe(TournamentChangeKinds.Lanes);
        other.Kinds.TryRead(out _).ShouldBeFalse();
    }

    [Fact(DisplayName = "Publishing everything should reach every stream")]
    public void PublishEverything_ShouldReachEveryStream()
    {
        // Arrange
        var hub = new LiveUpdateHub();
        using var first = hub.Subscribe(TournamentId.New(), Address)!;
        using var second = hub.Subscribe(TournamentId.New(), Address)!;

        // Act
        hub.PublishEverything();

        // Assert
        first.Kinds.Count.ShouldBe(TournamentChangeKinds.All.Count);
        second.Kinds.Count.ShouldBe(TournamentChangeKinds.All.Count);
    }

    [Fact(DisplayName = "The stream past the copy's limit should be refused")]
    public void Subscribe_ShouldReturnNull_WhenCopyIsFull()
    {
        // Arrange
        var hub = new LiveUpdateHub();
        var tournamentId = TournamentId.New();
        var open = Enumerable.Range(0, LiveUpdateHub.MaxStreams)
            .Select(i => hub.Subscribe(tournamentId, $"10.0.{i / LiveUpdateHub.MaxStreamsPerAddress}.1"))
            .ToList();

        // Act
        var refused = hub.Subscribe(tournamentId, "10.1.0.1");

        // Assert
        open.ShouldAllBe(subscription => subscription != null);
        refused.ShouldBeNull();
    }

    [Fact(DisplayName = "An address over its share should be refused while another address still gets a stream")]
    public void Subscribe_ShouldReturnNull_WhenAddressHasItsShare()
    {
        // Arrange
        var hub = new LiveUpdateHub();
        var tournamentId = TournamentId.New();
        var open = Enumerable.Range(0, LiveUpdateHub.MaxStreamsPerAddress)
            .Select(_ => hub.Subscribe(tournamentId, Address))
            .ToList();

        // Act
        var refused = hub.Subscribe(tournamentId, Address);
        using var other = hub.Subscribe(tournamentId, "10.0.0.2");

        // Assert
        open.ShouldAllBe(subscription => subscription != null);
        refused.ShouldBeNull();
        other.ShouldNotBeNull();
    }

    [Fact(DisplayName = "Nine addresses holding their full share should not fill a copy")]
    public void Subscribe_ShouldStillHaveRoom_WhenNineAddressesHoldTheirShare()
    {
        // Arrange
        var hub = new LiveUpdateHub();
        var tournamentId = TournamentId.New();

        for (var i = 0; i < 9 * LiveUpdateHub.MaxStreamsPerAddress; i++)
        {
            hub.Subscribe(tournamentId, $"10.0.{i / LiveUpdateHub.MaxStreamsPerAddress}.1");
        }

        // Act
        var subscription = hub.Subscribe(tournamentId, "10.1.0.1");

        // Assert
        subscription.ShouldNotBeNull();
    }

    [Fact(DisplayName = "Disposing a stream should free its place, and doing it twice should be safe")]
    public void Dispose_ShouldFreeThePlaceOnce_WhenCalledTwice()
    {
        // Arrange
        var hub = new LiveUpdateHub();
        var tournamentId = TournamentId.New();
        var open = Enumerable.Range(0, LiveUpdateHub.MaxStreamsPerAddress)
            .Select(_ => hub.Subscribe(tournamentId, Address)!)
            .ToList();

        // Act
        open[0].Dispose();
        open[0].Dispose();
        var replacement = hub.Subscribe(tournamentId, Address);
        var oneTooMany = hub.Subscribe(tournamentId, Address);

        // Assert
        replacement.ShouldNotBeNull();
        oneTooMany.ShouldBeNull();
    }

    [Fact(DisplayName = "A stream nobody is reading should not block the sender")]
    public void Publish_ShouldNotBlock_WhenChannelIsFull()
    {
        // Arrange
        var hub = new LiveUpdateHub();
        var update = LiveUpdateFactory.Create();
        using var subscription = hub.Subscribe(update.TournamentId, Address)!;

        // Act
        for (var i = 0; i < 100; i++)
        {
            hub.Publish(update);
        }

        // Assert
        subscription.Kinds.Count.ShouldBe(LiveUpdateHub.MaxWaitingMessages);
    }
}