using StronglyTypedIds;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Unique identifier for a pay amount.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct TaxPayAmountId;
