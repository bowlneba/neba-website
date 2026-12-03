using Neba.Api.Contacts;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed record BowlerAddressDto
{
    public required BowlerId Id { get; init; }

    public required Name Name { get; init; }

    public string? UsbcId { get; init; }

    public AddressDto? Address { get; init; }

    public required bool CannotBeVerified { get; init; }

    public string? SoftwareSendStatus { get; init; }

    public DateTimeOffset? SoftwareSendStatusAt { get; init; }

    public required bool IsNotSent { get; init; }

    public required bool CanRetrySend { get; init; }

    /// <summary>False when the bowler has no record in the management software, so nothing can be sent.</summary>
    public required bool IsInSoftware { get; init; }

    public required uint Version { get; init; }
}
