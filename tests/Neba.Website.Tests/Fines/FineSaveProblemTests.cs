using ErrorOr;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Fines;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class FineSaveProblemTests
{
    [Theory(DisplayName = "Each answer should say whether to reload and whether to save again")]
    [InlineData(ErrorType.Validation, false, true, TestDisplayName = "400 or 422")]
    [InlineData(ErrorType.Conflict, true, true, TestDisplayName = "409")]
    [InlineData(ErrorType.NotFound, true, false, TestDisplayName = "404")]
    [InlineData(ErrorType.Failure, true, false, TestDisplayName = "no answer")]
    [InlineData(ErrorType.Unexpected, true, false, TestDisplayName = "5xx")]
    public void From_ShouldOfferTheRightNextStep(ErrorType type, bool canReload, bool canSaveAgain)
    {
        // Arrange
        var error = Error.Custom((int)type, "Fine.Refused", "The API's reason.");

        // Act
        var problem = FineSaveProblem.From(error);

        // Assert
        problem.CanReload.ShouldBe(canReload);
        problem.CanSaveAgain.ShouldBe(canSaveAgain);
    }

    [Fact(DisplayName = "A refused permission should say so and allow another try")]
    public void From_ShouldSayPermissionWasRefused()
    {
        // Arrange
        var error = Error.Forbidden(
            "Fine.Forbidden",
            "Forbidden.",
            new Dictionary<string, object> { { ApiExecutor.PermissionRefusalKey, true } });

        // Act
        var problem = FineSaveProblem.From(error);

        // Assert
        problem.ShouldBe(new FineSaveProblem("You do not have permission to do this.", CanReload: false, CanSaveAgain: true));
    }

    [Fact(DisplayName = "Too many requests should give the API's reason and allow another try")]
    public void From_ShouldGiveTheReason_WhenTooManyRequests()
    {
        // Arrange
        var error = Error.Failure("Fine.TooManyRequests", "Wait a moment.");

        // Act
        var problem = FineSaveProblem.From(error);

        // Assert
        problem.ShouldBe(new FineSaveProblem("Wait a moment.", CanReload: false, CanSaveAgain: true));
    }
}
