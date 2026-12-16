using FluentValidation;

using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

internal sealed record PrepareTaxReturnsCommand : ICommand<PreparedFilingDto>
{
    public required TaxForm Form { get; init; }
    public required int TaxYear { get; init; }
    public required IReadOnlyDictionary<BowlerId, string> OverrideReasons { get; init; }
    public required FilingCaller Caller { get; init; }
}
