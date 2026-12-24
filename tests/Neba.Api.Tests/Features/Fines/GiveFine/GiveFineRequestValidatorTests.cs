using Neba.Api.Features.Fines.GiveFine;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.GiveFine;

[UnitTest]
[Component("Fines")]
public sealed class GiveFineRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = GiveFineRequestFactory.Create();

        // Act
        var result = new GiveFineRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a bad tournament ID")]
    public void Validate_ShouldFail_WhenTournamentIdIsInvalid()
    {
        // Arrange
        var request = GiveFineRequestFactory.Create(tournamentId: "abc");

        // Act
        var result = new GiveFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "GiveFineRequest.TournamentIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse a missing bowler")]
    public void Validate_ShouldFail_WhenBowlerIsMissing()
    {
        // Arrange
        var request = GiveFineRequestFactory.Create(bowlerId: "");

        // Act
        var result = new GiveFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "GiveFineRequest.BowlerIdRequired");
    }

    [Fact(DisplayName = "Validate should refuse an invalid fine")]
    public void Validate_ShouldFail_WhenFineIsInvalid()
    {
        // Arrange
        var request = GiveFineRequestFactory.Create(fine: BowlerFineInputFactory.Create(amount: 0));

        // Act
        var result = new GiveFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "BowlerFineInput.AmountNotPositive");
    }
}
