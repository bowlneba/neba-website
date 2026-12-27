using FluentValidation.TestHelper;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;

namespace Neba.Api.Tests.Features.BowlingCenters.SaveBowlingCenterLanes;

[UnitTest]
[Component("BowlingCenters")]
public sealed class SaveBowlingCenterLanesRequestValidatorTests
{
    private readonly SaveBowlingCenterLanesRequestValidator _validator = new();

    private Task<TestValidationResult<SaveBowlingCenterLanesRequest>> ValidateAsync(SaveBowlingCenterLanesRequest request)
        => _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

    private static SaveBowlingCenterLanesRequest With(params LaneRangeInput[] ranges)
        => SaveBowlingCenterLanesRequestFactory.Create(lanes: SaveBowlingCenterLanesInputFactory.Create(ranges: ranges));

    private static LaneRangeInput[] Many(int count)
        => [.. Enumerable.Repeat(LaneRangeInputFactory.Create(), count)];

    public static TheoryData<string, SaveBowlingCenterLanesRequest> ValidRequests => new()
    {
        { "Default", SaveBowlingCenterLanesRequestFactory.Create() },
        { "Placeholder", SaveBowlingCenterLanesRequestFactory.Create(certificationNumber: "x001") },
        { "Lane limits", With(LaneRangeInputFactory.Create(startLane: 1, endLane: 200, pinFallType: "SP")) },
        { "Most ranges", With(Many(50)) }
    };

    [Theory(DisplayName = "A well formed request should pass")]
    [MemberData(nameof(ValidRequests), DisableDiscoveryEnumeration = true)]
    public async Task Validate_ShouldPass(string scenario, SaveBowlingCenterLanesRequest request)
    {
        // Arrange
        scenario.ShouldNotBeNull();

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

#nullable disable
    public static TheoryData<string, SaveBowlingCenterLanesRequest> InvalidRequests => new()
    {
        { "CertificationNumberRequired", SaveBowlingCenterLanesRequestFactory.Create(certificationNumber: "") },
        { "CertificationNumberTooLong", SaveBowlingCenterLanesRequestFactory.Create(certificationNumber: "1234567") },
        { "LanesRequired", SaveBowlingCenterLanesRequestFactory.Create() with { Lanes = null } },
        { "RangesRequired", With() },
        { "TooManyRanges", With(Many(51)) },
        { "RangeRequired", With(LaneRangeInputFactory.Create(), null) },
        { "StartLaneOutOfRange", With(LaneRangeInputFactory.Create(startLane: 0)) },
        { "StartLaneOutOfRange", With(LaneRangeInputFactory.Create(startLane: 201)) },
        { "EndLaneOutOfRange", With(LaneRangeInputFactory.Create(endLane: 0)) },
        { "EndLaneOutOfRange", With(LaneRangeInputFactory.Create(endLane: 201)) },
        { "PinFallTypeUnknown", With(LaneRangeInputFactory.Create(pinFallType: "Free Fall")) }
    };
#nullable enable

    [Theory(DisplayName = "A badly formed request should fail with its own error code")]
    [MemberData(nameof(InvalidRequests), DisableDiscoveryEnumeration = true)]
    public async Task Validate_ShouldFail(string errorCode, SaveBowlingCenterLanesRequest request)
    {
        // Arrange

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe($"SaveBowlingCenterLanesRequest.{errorCode}");
    }
}
