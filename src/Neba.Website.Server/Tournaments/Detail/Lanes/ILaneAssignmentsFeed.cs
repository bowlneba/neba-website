namespace Neba.Website.Server.Tournaments.Detail.Lanes;

internal interface ILaneAssignmentsFeed
{
    /// <summary>
    /// Follows a tournament's lanes. <paramref name="onChange"/> runs on a background thread, one call at a time, and
    /// must return at once. Dispose the result to stop.
    /// </summary>
    ILaneAssignmentsSubscription Subscribe(string tournamentId, Action<LaneAssignmentsSnapshot> onChange);
}
