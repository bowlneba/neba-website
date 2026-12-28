using StronglyTypedIds;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Unique identifier for a tournament finalist.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TournamentFinalistId;
