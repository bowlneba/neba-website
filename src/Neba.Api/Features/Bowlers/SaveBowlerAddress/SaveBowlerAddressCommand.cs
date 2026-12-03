using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.SaveBowlerAddress;

/// <summary>Saves a picked match or, when <see cref="Typed"/> is set, an address as typed.</summary>
internal sealed record SaveBowlerAddressCommand
    : ICommand<Updated>
{
    public required BowlerId BowlerId { get; init; }

    public required uint Version { get; init; }

    public string? Unit { get; init; }

    public bool CannotBeVerified { get; init; }

    public string? MatchToken { get; init; }

    public TypedBowlerAddress? Typed { get; init; }
}
