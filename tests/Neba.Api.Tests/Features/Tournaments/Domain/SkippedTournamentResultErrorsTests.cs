using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SkippedTournamentResultErrorsTests
{
    // Error is not serializable, so the theory passes the code and looks the error up.
    private static readonly Dictionary<string, Error> ErrorsByCode = new(StringComparer.Ordinal)
    {
        ["SkippedTournamentResult.LegacyBowlerId.Invalid"] = SkippedTournamentResultErrors.LegacyBowlerIdInvalid(0),
        ["SkippedTournamentResult.RowCount.Invalid"] = SkippedTournamentResultErrors.RowCountInvalid(0),
        ["SkippedTournamentResult.SoftwarePrizeMoney.Invalid"] = SkippedTournamentResultErrors.SoftwarePrizeMoneyInvalid,
        ["SkippedTournamentResult.ErrorCode.Required"] = SkippedTournamentResultErrors.ErrorCodeRequired,
        ["SkippedTournamentResult.ErrorCode.TooLong"] = SkippedTournamentResultErrors.ErrorCodeTooLong(101),
        ["SkippedTournamentResult.ErrorCode.NotAllowed"] = SkippedTournamentResultErrors.ErrorCodeNotAllowed(SkippedResultReason.DuplicateRows),
    };

    public static TheoryData<string> Codes => [.. ErrorsByCode.Keys];

    [Theory(DisplayName = "Each error should have its code and be a validation error")]
    [MemberData(nameof(Codes))]
    public void Error_ShouldHaveCodeAndBeValidation(string code)
    {
        // Arrange
        var error = ErrorsByCode[code];

        // Act
        var type = error.Type;

        // Assert
        error.Code.ShouldBe(code);
        type.ShouldBe(ErrorType.Validation);
    }
}
