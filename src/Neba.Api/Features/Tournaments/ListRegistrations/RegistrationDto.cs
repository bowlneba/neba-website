using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed record RegistrationDto
{
    public required RegistrationId Id { get; init; }

    public required BowlerId BowlerId { get; init; }

    public required string BowlerName { get; init; }

    public required string Status { get; init; }

    public required int? LaneNumber { get; init; }

    public required string? SpotLetter { get; init; }

    public required bool BoughtMembership { get; init; }

    public required bool IsReentry { get; init; }

    public required bool HallOfFame { get; init; }

    public required SideCutId? SideCutId { get; init; }

    public required bool SideCutUnknown { get; init; }
}