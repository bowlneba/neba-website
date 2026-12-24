using System.Threading.Channels;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.LiveUpdates;

/// <summary>
/// The live update streams open on this copy of the API, by tournament.
/// </summary>
internal sealed class LiveUpdateHub
{
    /// <summary>
    /// The most streams one copy holds. A copy of the website needs one for each tournament being watched, so only
    /// misuse reaches this: the stream is open to anyone.
    /// </summary>
    internal const int MaxStreams = 500;

    /// <summary>
    /// The most streams one address holds, so that one outsider cannot take every place. A copy of the website opens
    /// all of its streams from one address, one for each scheduled tournament being watched.
    /// </summary>
    internal const int MaxStreamsPerAddress = 50;

    // The reader asks for everything again, so one waiting message of a kind is as good as ten.
    internal const int MaxWaitingMessages = 16;

    private readonly Lock _gate = new();
    private readonly Dictionary<TournamentId, HashSet<Subscription>> _byTournament = [];
    private readonly Dictionary<string, int> _byAddress = [];
    private int _count;

    /// <summary>
    /// Starts listening for a tournament; null when this copy, or this address's share of it, is full. Dispose it to stop.
    /// </summary>
    public Subscription? Subscribe(TournamentId tournamentId, string address)
    {
        Subscription subscription;

        lock (_gate)
        {
            var fromAddress = _byAddress.GetValueOrDefault(address);

            if (_count >= MaxStreams || fromAddress >= MaxStreamsPerAddress)
            {
                return null;
            }

            if (!_byTournament.TryGetValue(tournamentId, out var subscriptions))
            {
                _byTournament[tournamentId] = subscriptions = [];
            }

            subscription = new Subscription(this, tournamentId, address);
            subscriptions.Add(subscription);
            _byAddress[address] = fromAddress + 1;
            _count++;
        }

        LiveUpdateMetrics.StreamOpened();

        return subscription;
    }

    /// <summary>Hands a message to every stream for its tournament.</summary>
    public void Publish(LiveUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        lock (_gate)
        {
            if (!_byTournament.TryGetValue(update.TournamentId, out var subscriptions))
            {
                return;
            }

            foreach (var subscription in subscriptions)
            {
                subscription.Write(update.Kind);
            }
        }
    }

    /// <summary>Tells every stream that anything may have changed, after messages may have been missed.</summary>
    public void PublishEverything()
    {
        lock (_gate)
        {
            foreach (var subscription in _byTournament.Values.SelectMany(subscriptions => subscriptions))
            {
                foreach (var kind in TournamentChangeKinds.All)
                {
                    subscription.Write(kind);
                }
            }
        }
    }

    private void Remove(Subscription subscription)
    {
        lock (_gate)
        {
            if (!_byTournament.TryGetValue(subscription.TournamentId, out var subscriptions)
                || !subscriptions.Remove(subscription))
            {
                return;
            }

            if (subscriptions.Count == 0)
            {
                _byTournament.Remove(subscription.TournamentId);
            }

            if (--_byAddress[subscription.Address] == 0)
            {
                _byAddress.Remove(subscription.Address);
            }

            _count--;
        }

        LiveUpdateMetrics.StreamClosed();
    }

    /// <summary>One open stream's place in the hub.</summary>
    internal sealed class Subscription(LiveUpdateHub hub, TournamentId tournamentId, string address) : IDisposable
    {
        // DropWrite never blocks the sender. A full channel already holds a message the reader has yet to act on.
        private readonly Channel<string> _kinds = Channel.CreateBounded<string>(
            new BoundedChannelOptions(MaxWaitingMessages) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

        public TournamentId TournamentId { get; } = tournamentId;

        public string Address { get; } = address;

        public ChannelReader<string> Kinds => _kinds.Reader;

        public void Write(string kind) => _kinds.Writer.TryWrite(kind);

        public void Dispose()
        {
            hub.Remove(this);
            _kinds.Writer.TryComplete();
        }
    }
}