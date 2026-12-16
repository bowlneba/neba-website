using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal sealed record FilerReturnResult<TValue>(
    TaxReturnId Id, FilerReturnOutcome Outcome, TValue? Value = null, FilerError? Error = null)
    where TValue : class;
