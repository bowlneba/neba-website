using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal sealed record VendorConsent(ConsentStatus? Consent, OnlineAccessStatus? OnlineAccess);
