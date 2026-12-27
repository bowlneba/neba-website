using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;

internal sealed record SaveBowlingCenterLanesCommand
    : ICommand<Updated>
{
    public required string CertificationNumber { get; init; }

    public required uint Version { get; init; }

    public required IReadOnlyCollection<SaveBowlingCenterLanesCommandRange> Ranges { get; init; }
}

internal sealed record SaveBowlingCenterLanesCommandRange
{
    public required int StartLane { get; init; }

    public required int EndLane { get; init; }

    public required string PinFallType { get; init; }
}
