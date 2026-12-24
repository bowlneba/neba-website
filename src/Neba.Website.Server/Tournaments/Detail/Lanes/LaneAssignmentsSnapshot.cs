using Neba.Website.Server.LiveUpdates;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>What an open page shows: the last list read, and whether it is being kept up to date.</summary>
internal sealed record LaneAssignmentsSnapshot
{
    public static LaneAssignmentsSnapshot Initial { get; } = new() { State = LiveState.Connecting };

    public required LiveState State { get; init; }

    /// <summary>Null until the first read succeeds.</summary>
    public LaneAssignmentsViewModel? Lanes { get; init; }

    public DateTimeOffset? LastReadAt { get; init; }
}
