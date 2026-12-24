using Neba.Api.Features.Fines.RecordFinePayment;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.RecordFinePayment;

[UnitTest]
[Component("Fines")]
public sealed class RecordFinePaymentRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = RecordFinePaymentRequestFactory.Create();

        // Act
        var result = new RecordFinePaymentRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a bad fine ID")]
    public void Validate_ShouldFail_WhenFineIdIsInvalid()
    {
        // Arrange
        var request = RecordFinePaymentRequestFactory.Create(fineId: "abc");

        // Act
        var result = new RecordFinePaymentRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "RecordFinePaymentRequest.FineIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse a bad tournament ID")]
    public void Validate_ShouldFail_WhenTournamentIdIsInvalid()
    {
        // Arrange
        var request = RecordFinePaymentRequestFactory.Create(tournamentId: "abc");

        // Act
        var result = new RecordFinePaymentRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "RecordFinePaymentRequest.TournamentIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse a bad squad ID")]
    public void Validate_ShouldFail_WhenSquadIdIsInvalid()
    {
        // Arrange
        var request = RecordFinePaymentRequestFactory.Create(squadId: "abc");

        // Act
        var result = new RecordFinePaymentRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "RecordFinePaymentRequest.SquadIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse a missing date")]
    public void Validate_ShouldFail_WhenPaidOnIsMissing()
    {
        // Arrange
        var request = RecordFinePaymentRequestFactory.Create(paidOn: default(DateOnly));

        // Act
        var result = new RecordFinePaymentRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "RecordFinePaymentRequest.PaidOnRequired");
    }
}
