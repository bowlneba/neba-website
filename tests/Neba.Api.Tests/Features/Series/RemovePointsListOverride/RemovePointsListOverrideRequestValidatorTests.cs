using Neba.Api.Features.Series.RemovePointsListOverride;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.RemovePointsListOverride;

[UnitTest]
[Component("Series")]
public sealed class RemovePointsListOverrideRequestValidatorTests
{
    private readonly RemovePointsListOverrideRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should pass for a valid request")]
    public async Task Validate_ShouldPass_ForValidRequest()
    {
        // Arrange
        var request = RemovePointsListOverrideRequestFactory.Create();

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should fail with IdInvalidLength for a short Series id")]
    public async Task Validate_ShouldFail_ForShortId()
    {
        // Arrange
        var request = RemovePointsListOverrideRequestFactory.Create(id: "short");

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("RemovePointsListOverrideRequest.IdInvalidLength");
    }

    [Fact(DisplayName = "Validate should fail with OverrideIdInvalidLength for a short override id")]
    public async Task Validate_ShouldFail_ForShortOverrideId()
    {
        // Arrange
        var request = RemovePointsListOverrideRequestFactory.Create(overrideId: "short");

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("RemovePointsListOverrideRequest.OverrideIdInvalidLength");
    }

    [Fact(DisplayName = "Validate should fail with VersionRequired when the Version is missing")]
    public async Task Validate_ShouldFail_WhenVersionIsMissing()
    {
        // Arrange
        var request = RemovePointsListOverrideRequestFactory.Create(omitVersion: true);

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("RemovePointsListOverrideRequest.VersionRequired");
    }

    [Fact(DisplayName = "Validate should fail with VersionInvalid for a negative Version")]
    public async Task Validate_ShouldFail_ForNegativeVersion()
    {
        // Arrange
        var request = RemovePointsListOverrideRequestFactory.Create(version: -1);

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("RemovePointsListOverrideRequest.VersionInvalid");
    }
}