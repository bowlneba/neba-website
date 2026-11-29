using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.CreatePointsListOverride;

internal sealed record CreatePointsListOverrideCommand
    : ICommand<CreatedPointsListOverride>
{
    public required SeriesId SeriesId { get; init; }

    public required OverrideKind Kind { get; init; }

    public required BowlerId BowlerId { get; init; }

    /// <summary>The bowler's points. Used by an Add only.</summary>
    public int? Points { get; init; }

    public required string Reason { get; init; }

    public required Ulid CallerUserId { get; init; }

    public required int Version { get; init; }
}

internal sealed record CreatedPointsListOverride(PointsListOverrideId OverrideId, int Version);