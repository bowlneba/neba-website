using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;

internal sealed class CheckAllUnverifiedTinsRequestValidator
    : Validator<CheckAllUnverifiedTinsRequest>
{
    public CheckAllUnverifiedTinsRequestValidator()
        => RuleFor(r => r.Year).IsTaxYear("CheckAllUnverifiedTinsRequest");
}
