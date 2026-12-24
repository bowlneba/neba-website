using StronglyTypedIds;

namespace Neba.Api.Features.Fines.Domain;

/// <summary>Unique identifier for a bowler fine.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct BowlerFineId;
