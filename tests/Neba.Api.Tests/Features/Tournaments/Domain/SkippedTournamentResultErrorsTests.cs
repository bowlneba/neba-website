using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SkippedTournamentResultErrorsTests
{
    public static TheoryData<string, Error> Errors => new()
    {
        { "SkippedTournamentResult.LegacyBowlerId.Invalid", SkippedTournamentResultErrors.LegacyBowlerIdInvalid(0) },
        { "SkippedTournamentResult.RowCount.Invalid", SkippedTournamentResultErrors.RowCountInvalid(0) },
        { "SkippedTournamentResult.SoftwarePrizeMoney.Invalid", SkippedTournamentResultErrors.SoftwarePrizeMoneyInvalid },
        { "SkippedTournamentResult.ErrorCode.Required", SkippedTournamentResultErrors.ErrorCodeRequired },
        { "SkippedTournamentResult.ErrorCode.TooLong", SkippedTournamentResultErrors.ErrorCodeTooLong(101) },
        { "SkippedTournamentResult.ErrorCode.NotAllowed", SkippedTournamentResultErrors.ErrorCodeNotAllowed(SkippedResultReason.DuplicateRows) },
    };

    [Theory(DisplayName = "Each error should have its code and be a validation error")]
    [MemberData(nameof(Errors))]
    public void Error_ShouldHaveCodeAndBeValidation(string code, Error error)
    {
        // Arrange & Act
        var type = error.Type;

        // Assert
        error.Code.ShouldBe(code);
        type.ShouldBe(ErrorType.Validation);
    }
}
