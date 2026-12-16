using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal sealed record VendorReturnStatus(
    VendorFilingStatus Filing,
    OnlineAccessStatus? OnlineAccess = null,
    MailingStatus? Mailing = null,
    FilerError? Rejection = null);
