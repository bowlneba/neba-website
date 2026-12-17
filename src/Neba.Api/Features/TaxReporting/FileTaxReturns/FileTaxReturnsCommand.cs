using ErrorOr;

using FluentValidation;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

internal sealed record FileTaxReturnsCommand(TaxForm Form, int TaxYear, int ExpectedCount, FilingCaller Caller)
    : ICommand<QueuedFilingDto>;