using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.RemovePointsListOverride;

internal sealed record RemovePointsListOverrideCommand
    : ICommand<Deleted>
{
    public required SeriesId SeriesId { get; init; }

    public required PointsListOverrideId OverrideId { get; init; }

    public required int Version { get; init; }
}