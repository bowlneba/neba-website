using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// One draft to create. Holds the SSN's ciphertext, never digits. The filer refuses it when the SSN's hash differs
/// from the draft's.
/// </summary>
internal sealed record NewReturn
{
    public required TaxReturnId Id { get; init; }

    public required BowlerId BowlerId { get; init; }

    public required TaxReturnDraftInput Draft { get; init; }

    public required DeliveryMethod Delivery { get; init; }

    public required TinSsn Ssn { get; init; }

    public override string ToString() => Id.ToString();
}
