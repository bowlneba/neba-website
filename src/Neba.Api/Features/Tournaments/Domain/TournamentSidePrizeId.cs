using StronglyTypedIds;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Unique identifier for a side prize.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TournamentSidePrizeId;
