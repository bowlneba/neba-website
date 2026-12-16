using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>A reply to a request about several returns. <see cref="Error"/> is set for a whole-request refusal.</summary>
internal sealed record FilerReply<TValue>(
    FilerCallOutcome Outcome, IReadOnlyList<FilerReturnResult<TValue>> Returns, FilerError? Error = null)
    where TValue : class
{
    public FilerReturnResult<TValue> For(TaxReturnId id)
        => Returns.FirstOrDefault(result => result.Id == id)
            ?? new FilerReturnResult<TValue>(id, FilerReturnOutcome.Unknown);
}
