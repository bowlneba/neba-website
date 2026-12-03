using Neba.Api.Domain;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>Raised when a bowler's verified address is queued to be sent to the organization management software.</summary>
public sealed record BowlerAddressSendRequested
    : IDomainEvent
{
    /// <summary>The bowler whose address is to be sent.</summary>
    public required BowlerId BowlerId { get; init; }
}
