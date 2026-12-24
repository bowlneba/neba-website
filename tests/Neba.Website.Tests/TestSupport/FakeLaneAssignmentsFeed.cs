using Neba.TestFactory.Tournaments;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Tests.TestSupport;

internal sealed class FakeLaneAssignmentsFeed : ILaneAssignmentsFeed
{
    private readonly List<Subscription> _subscriptions = [];

    public LaneAssignmentsSnapshot Current { get; set; } = LaneAssignmentsSnapshot.Initial;

    public int SubscriberCount => _subscriptions.Count;

    /// <summary>The newest subscriber's callback, kept after it unsubscribes: the real feed can be mid-call then.</summary>
    public Action<LaneAssignmentsSnapshot>? LastCallback { get; private set; }

    public string? LastTournamentId { get; private set; }

    public ILaneAssignmentsSubscription Subscribe(string tournamentId, Action<LaneAssignmentsSnapshot> onChange)
    {
        LastTournamentId = tournamentId;
        var subscription = new Subscription(this, onChange);
        _subscriptions.Add(subscription);
        LastCallback = onChange;

        return subscription;
    }

    public void Publish(LaneAssignmentsSnapshot snapshot)
    {
        Current = snapshot;

        foreach (var subscription in _subscriptions.ToList())
        {
            subscription.OnChange(snapshot);
        }
    }

    public void Show(LaneAssignmentsViewModel lanes, LiveState state = LiveState.Live)
        => Publish(LaneAssignmentsSnapshotFactory.Create(state, lanes));

    private sealed class Subscription(FakeLaneAssignmentsFeed feed, Action<LaneAssignmentsSnapshot> onChange)
        : ILaneAssignmentsSubscription
    {
        public Action<LaneAssignmentsSnapshot> OnChange { get; } = onChange;

        public LaneAssignmentsSnapshot Current => feed.Current;

        public void Dispose() => feed._subscriptions.Remove(this);
    }
}