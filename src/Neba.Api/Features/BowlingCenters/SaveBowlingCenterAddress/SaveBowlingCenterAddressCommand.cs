using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;

internal sealed record SaveBowlingCenterAddressCommand
    : ICommand<Updated>
{
    public required string CertificationNumber { get; init; }

    public required uint Version { get; init; }

    public required string MatchToken { get; init; }

    public string? Unit { get; init; }
}
