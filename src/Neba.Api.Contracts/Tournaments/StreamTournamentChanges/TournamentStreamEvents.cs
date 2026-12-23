namespace Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

/// <summary>The event names on a tournament's change stream.</summary>
public static class TournamentStreamEvents
{
    /// <summary>First on every stream. Read the data after this one, so no change is missed.</summary>
    public const string Listening = "listening";

    /// <summary>Something changed.</summary>
    public const string Changed = "changed";

    /// <summary>Nothing changed, and the stream is still open.</summary>
    public const string Heartbeat = "heartbeat";
}
