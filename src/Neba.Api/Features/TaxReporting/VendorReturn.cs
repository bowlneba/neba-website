using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Our return and the vendor's record of it.</summary>
internal sealed record VendorReturn(TaxReturnId Id, string RecordId);
