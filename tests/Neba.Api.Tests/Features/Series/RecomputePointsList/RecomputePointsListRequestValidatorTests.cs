using Neba.Api.Features.Series.RecomputePointsList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.RecomputePointsList;

[UnitTest]
[Component("Series")]
public sealed class RecomputePointsListRequestValidatorTests
{
    private readonly RecomputePointsListRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should pass for a valid request")]
    public async Task Validate_ShouldPass_ForValidRequest()
    {
        // Arrange
        var request = RecomputePointsListRequestFactory.Create();

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should fail with IdInvalidLength for a short Series id")]
    public async Task Validate_ShouldFail_ForShortId()
    {
        // Arrange
        var request = RecomputePointsListRequestFactory.Create(id: "short");

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("RecomputePointsListRequest.IdInvalidLength");
    }

#nullable disable
    [Fact(DisplayName = "Validate should fail with RecomputationRequired when the recomputation is null")]
    public async Task Validate_ShouldFail_WhenRecomputationIsNull()
    {
        // Arrange
        var request = RecomputePointsListRequestFactory.Create() with { Recomputation = null };

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("RecomputePointsListRequest.RecomputationRequired");
    }
#nullable enable

    [Fact(DisplayName = "Validate should fail with VersionInvalid for a negative Version")]
    public async Task Validate_ShouldFail_ForNegativeVersion()
    {
        // Arrange
        var request = RecomputePointsListRequestFactory.Create(recomputation: RecomputePointsListInputFactory.Create(version: -1));

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("RecomputePointsListRequest.VersionInvalid");
    }
}