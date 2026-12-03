using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.ResendBowlerAddress;

internal sealed record ResendBowlerAddressCommand
    : ICommand<Success>
{
    public required BowlerId BowlerId { get; init; }
}
