namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Everything a draft was built from. A difference makes the draft out of date.</summary>
internal sealed record TaxReturnDraftInput(
    RecipientName Name,
    RecipientAddress Address,
    string? Email,
    ReturnAmounts Amounts,
    string SsnHash)
{
    public override string ToString() => "[REDACTED]";
}
