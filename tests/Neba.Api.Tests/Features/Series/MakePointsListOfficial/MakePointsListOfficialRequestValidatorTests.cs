using Neba.Api.Features.Series.MakePointsListOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.MakePointsListOfficial;

[UnitTest]
[Component("Series")]
public sealed class MakePointsListOfficialRequestValidatorTests
{
    private readonly MakePointsListOfficialRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should pass for a valid request")]
    public async Task Validate_ShouldPass_ForValidRequest()
    {
        // Arrange
        var request = MakePointsListOfficialRequestFactory.Create();

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should fail with IdInvalidLength for a short Series id")]
    public async Task Validate_ShouldFail_ForShortId()
    {
        // Arrange
        var request = MakePointsListOfficialRequestFactory.Create(id: "short");

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("MakePointsListOfficialRequest.IdInvalidLength");
    }

#nullable disable
    [Fact(DisplayName = "Validate should fail with OfficialRequired when the confirmation is null")]
    public async Task Validate_ShouldFail_WhenOfficialIsNull()
    {
        // Arrange
        var request = MakePointsListOfficialRequestFactory.Create() with { Official = null };

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("MakePointsListOfficialRequest.OfficialRequired");
    }
#nullable enable

    [Fact(DisplayName = "Validate should fail with VersionInvalid for a negative Version")]
    public async Task Validate_ShouldFail_ForNegativeVersion()
    {
        // Arrange
        var request = MakePointsListOfficialRequestFactory.Create(version: -1);

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("MakePointsListOfficialRequest.VersionInvalid");
    }
}