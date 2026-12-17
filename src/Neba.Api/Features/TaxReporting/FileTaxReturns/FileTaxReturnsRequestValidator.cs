using ErrorOr;

using FastEndpoints;

using FluentValidation;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.FileTaxReturns;

internal sealed class FileTaxReturnsRequestValidator
    : Validator<FileTaxReturnsRequest>
{
    public FileTaxReturnsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("FileTaxReturnsRequest");
        RuleFor(r => r.Form).IsTaxForm("FileTaxReturnsRequest");

        RuleFor(r => r.Transmission)
            .NotNull()
            .WithErrorCode("FileTaxReturnsRequest.TransmissionRequired")
            .WithMessage("The transmission is required.");

        When(r => r.Transmission is not null, ()
            => RuleFor(r => r.Transmission.ExpectedCount)
                .GreaterThan(0)
                .WithErrorCode("FileTaxReturnsRequest.ExpectedCountInvalid")
                .WithMessage("The count must be more than zero."));
    }
}