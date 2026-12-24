using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Fines.ListRegisteredBowlers;

internal sealed record RegisteredBowlerDto
{
    public required BowlerId Id { get; init; }

    public required Name Name { get; init; }

    public string? UsbcId { get; init; }
}
