using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A side prize as asked for.</summary>
internal sealed record SidePrizeDefinition(
    SidePrizeKind Kind, BallPrizeReason? BallReason, BowlerId BowlerId, decimal? Amount, bool IsScholarship);
