using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>What a mail order did. <see cref="Ordered"/> and <see cref="Refused"/> hold rows of this call only.</summary>
internal sealed record MailOrderResult(
    FilerCallOutcome Outcome,
    IReadOnlyList<TaxReturn> Ordered,
    IReadOnlyList<TaxReturn> NotYetAllowed,
    IReadOnlyList<TaxReturn> Refused,
    IReadOnlyList<TaxReturn> Unknown);
