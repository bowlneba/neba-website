namespace Neba.Website.Server.Tournaments.Detail.Lanes;

internal interface ILaneAssignmentsSubscription : IDisposable
{
    /// <summary>What was known when the subscription started.</summary>
    LaneAssignmentsSnapshot Current { get; }
}
