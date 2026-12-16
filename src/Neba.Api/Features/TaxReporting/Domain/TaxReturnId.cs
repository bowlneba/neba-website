using StronglyTypedIds;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Unique identifier for a tax return.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TaxReturnId;
