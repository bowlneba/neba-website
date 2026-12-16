using StronglyTypedIds;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Unique identifier for a tax filing action.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TaxFilingId;
