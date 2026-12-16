using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>What happened when drafts were removed at the vendor.</summary>
internal sealed record VendorDraftCheck(
    IReadOnlyList<TaxReturn> Removed, IReadOnlyList<TaxReturn> Sent, IReadOnlyList<TaxReturn> Unconfirmed);
