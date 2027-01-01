using StronglyTypedIds;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Unique identifier for a side prize fund's paid place.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct SidePrizeFundPlaceId;
