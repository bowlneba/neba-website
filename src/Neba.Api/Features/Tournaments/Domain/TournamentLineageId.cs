using StronglyTypedIds;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Unique identifier for a tournament's lineage.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TournamentLineageId;
