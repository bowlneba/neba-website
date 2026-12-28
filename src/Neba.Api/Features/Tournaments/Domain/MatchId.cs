using StronglyTypedIds;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Unique identifier for a match.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct MatchId;
