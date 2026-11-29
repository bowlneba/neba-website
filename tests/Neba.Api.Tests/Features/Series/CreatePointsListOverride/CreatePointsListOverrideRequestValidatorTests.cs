using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.CreatePointsListOverride;
using Neba.Api.Features.Series.CreatePointsListOverride;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Series.CreatePointsListOverride;

[UnitTest]
[Component("Series")]
public sealed class CreatePointsListOverrideRequestValidatorTests
{
    private readonly CreatePointsListOverrideRequestValidator _validator = new();

    private static CreatePointsListOverrideRequest Request(int kind, int? points, string reason = "Printed list.", int version = 0)
        => new()
        {
            Id = new string('0', 26),
            PointsListOverride = new CreatePointsListOverrideInput
            {
                Kind = kind,
                BowlerId = new string('2', 26),
                Points = points,
                Reason = reason,
                Version = version,
            },
        };

    [Theory(DisplayName = "Validate should pass for an Add with points and a Clear without")]
    [InlineData(OverrideKindValues.Add, 100, TestDisplayName = "kind Add, points 100")]
    [InlineData(OverrideKindValues.Clear, null, TestDisplayName = "kind Clear, points null")]
    public async Task Validate_ShouldPass_ForValidRequest(int kind, int? points)
    {
        // Arrange
        var request = Request(kind, points);

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should fail for an Add without points above zero, an unknown kind, no reason or a negative Version")]
    [InlineData(OverrideKindValues.Add, null, "Why.", 0, "PointsRequired", TestDisplayName = "kind Add, points null, reason Why., version 0, code PointsRequired")]
    [InlineData(OverrideKindValues.Add, 0, "Why.", 0, "PointsInvalid", TestDisplayName = "kind Add, points 0, reason Why., version 0, code PointsInvalid")]
    [InlineData(99, 10, "Why.", 0, "KindInvalid", TestDisplayName = "kind 99, points 10, reason Why., version 0, code KindInvalid")]
    [InlineData(OverrideKindValues.Clear, null, "", 0, "ReasonRequired", TestDisplayName = "kind Clear, points null, reason empty, version 0, code ReasonRequired")]
    [InlineData(OverrideKindValues.Clear, null, "Why.", -1, "VersionInvalid", TestDisplayName = "kind Clear, points null, reason Why., version -1, code VersionInvalid")]
    public async Task Validate_ShouldFail_ForBadInput(int kind, int? points, string reason, int version, string code)
    {
        // Arrange
        var request = Request(kind, points, reason, version);

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("CreatePointsListOverrideRequest." + code);
    }

#nullable disable
    [Fact(DisplayName = "Validate should fail with PointsListOverrideRequired when the override is null")]
    public async Task Validate_ShouldFail_WhenOverrideIsNull()
    {
        // Arrange
        var request = Request(OverrideKindValues.Clear, null) with { PointsListOverride = null };

        // Act
        var result = await _validator.ValidateAsync(request, TestContext.Current.CancellationToken);

        // Assert
        result.Errors.Select(e => e.ErrorCode).ShouldContain("CreatePointsListOverrideRequest.PointsListOverrideRequired");
    }
#nullable enable
}