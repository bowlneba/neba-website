using StronglyTypedIds;

namespace Neba.Api.Features.Fines.Domain;

/// <summary>Unique identifier for a fine template.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct FineTemplateId;
