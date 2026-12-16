using FluentValidation;

using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

internal sealed record PreparedFilingDto(TaxFilingId FilingId, int ReturnCount);
