using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers.ListBowlerAddresses;

internal sealed record BowlerAddressListItemDto
{
    public required BowlerId Id { get; init; }

    public required Name Name { get; init; }

    public string? UsbcId { get; init; }

    public string? City { get; init; }

    public string? Region { get; init; }

    public string? SoftwareSendStatus { get; init; }

    public DateTimeOffset? SoftwareSendStatusAt { get; init; }

    public required bool IsNotSent { get; init; }
}
