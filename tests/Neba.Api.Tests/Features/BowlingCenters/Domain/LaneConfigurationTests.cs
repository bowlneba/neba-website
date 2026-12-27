using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;

namespace Neba.Api.Tests.Features.BowlingCenters.Domain;

[UnitTest]
[Component("BowlingCenters")]
public sealed class LaneConfigurationTests
{
    #region Create — required ranges

#nullable disable
    [Fact(DisplayName = "Create returns error when ranges is null")]
    public void Create_ShouldReturnError_WhenRangesIsNull()
    {
        // Act
        var result = LaneConfiguration.Create(null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("LaneConfiguration.Ranges.Required");
    }
#nullable enable

    [Fact(DisplayName = "Create returns error when ranges is empty")]
    public void Create_ShouldReturnError_WhenRangesIsEmpty()
    {
        // Act
        var result = LaneConfiguration.Create([]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("LaneConfiguration.Ranges.Required");
    }

    #endregion

    #region Create — overlapping ranges

    [Fact(DisplayName = "Create returns error when ranges overlap")]
    public void Create_ShouldReturnError_WhenRangesOverlap()
    {
        // Arrange
        var a = LaneRangeFactory.Create(startLane: 1, endLane: 10);
        var b = LaneRangeFactory.Create(startLane: 5, endLane: 14);

        // Act
        var result = LaneConfiguration.Create([a, b]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("LaneConfiguration.Ranges.Overlapping");
    }

    [Fact(DisplayName = "Create returns error when next range starts within previous range")]
    public void Create_ShouldReturnError_WhenRangesShareEndLane()
    {
        // Arrange
        var a = LaneRangeFactory.Create(startLane: 1, endLane: 10);
        var b = LaneRangeFactory.Create(startLane: 9, endLane: 20);

        // Act
        var result = LaneConfiguration.Create([a, b]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("LaneConfiguration.Ranges.Overlapping");
    }

    #endregion

    #region Create — adjacent ranges

    [Fact(DisplayName = "Create returns error when adjacent ranges have the same pin fall type")]
    public void Create_ShouldReturnError_WhenAdjacentRangesHaveSamePinFallType()
    {
        // Arrange
        var a = LaneRangeFactory.Create(startLane: 1, endLane: 10, pinFallType: PinFallType.FreeFall);
        var b = LaneRangeFactory.Create(startLane: 11, endLane: 20, pinFallType: PinFallType.FreeFall);

        // Act
        var result = LaneConfiguration.Create([a, b]);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("LaneConfiguration.Ranges.Adjacent");
    }

    [Fact(DisplayName = "Create succeeds when adjacent ranges have different pin fall types")]
    public void Create_ShouldSucceed_WhenAdjacentRangesHaveDifferentPinFallTypes()
    {
        // Arrange
        var a = LaneRangeFactory.Create(startLane: 1, endLane: 10, pinFallType: PinFallType.FreeFall);
        var b = LaneRangeFactory.Create(startLane: 11, endLane: 20, pinFallType: PinFallType.StringPin);

        // Act
        var result = LaneConfiguration.Create([a, b]);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    #endregion

    #region Create — messages

    [Theory(DisplayName = "Create names both ranges in the error message")]
    [InlineData(1, 10, 5, 14, "Ranges 1-10 and 5-14 overlap.", TestDisplayName = "Overlapping ranges")]
    [InlineData(1, 10, 11, 20, "Ranges 1-10 and 11-20 touch and have the same pin fall type. Enter them as one range.", TestDisplayName = "Adjacent ranges")]
    public void Create_ShouldNameBothRanges_InErrorMessage(int firstStart, int firstEnd, int secondStart, int secondEnd, string expected)
    {
        // Arrange
        var a = LaneRangeFactory.Create(startLane: firstStart, endLane: firstEnd);
        var b = LaneRangeFactory.Create(startLane: secondStart, endLane: secondEnd);

        // Act
        var result = LaneConfiguration.Create([b, a]);

        // Assert
        result.FirstError.Description.ShouldBe(expected);
    }

    [Fact(DisplayName = "Create catches a range inside a longer range that is not its neighbor")]
    public void Create_ShouldReturnError_WhenRangeIsInsideLongRange()
    {
        // Arrange
        var outer = LaneRangeFactory.Create(startLane: 1, endLane: 40);
        var first = LaneRangeFactory.Create(startLane: 5, endLane: 8);
        var second = LaneRangeFactory.Create(startLane: 21, endLane: 24);

        // Act
        var result = LaneConfiguration.Create([outer, first, second]);

        // Assert
        result.Errors.Select(error => error.Description).ShouldBe(
        [
            "Ranges 1-40 and 5-8 overlap.",
            "Ranges 1-40 and 21-24 overlap."
        ]);
    }

    [Fact(DisplayName = "Create reports every problem at once")]
    public void Create_ShouldReturnAllErrors_WhenSeveralProblemsExist()
    {
        // Arrange
        var a = LaneRangeFactory.Create(startLane: 1, endLane: 10);
        var b = LaneRangeFactory.Create(startLane: 9, endLane: 20);
        var c = LaneRangeFactory.Create(startLane: 21, endLane: 30);

        // Act
        var result = LaneConfiguration.Create([a, b, c]);

        // Assert
        result.Errors.Select(error => error.Code).ShouldBe(
        [
            "LaneConfiguration.Ranges.Overlapping",
            "LaneConfiguration.Ranges.Adjacent"
        ]);
    }

    #endregion

    #region Create — valid

    [Fact(DisplayName = "Create succeeds with a single range")]
    public void Create_ShouldSucceed_WithSingleRange()
    {
        // Arrange
        var range = LaneRangeFactory.Create();

        // Act
        var result = LaneConfiguration.Create([range]);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Ranges.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Create succeeds with multiple non-adjacent ranges of the same type")]
    public void Create_ShouldSucceed_WithMultipleNonAdjacentRangesSameType()
    {
        // Arrange — gap at lanes 23-26, classic split center scenario
        var a = LaneRangeFactory.Create(startLane: 1, endLane: 22, pinFallType: PinFallType.FreeFall);
        var b = LaneRangeFactory.Create(startLane: 27, endLane: 60, pinFallType: PinFallType.FreeFall);

        // Act
        var result = LaneConfiguration.Create([a, b]);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Ranges.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Create sorts ranges by start lane")]
    public void Create_ShouldSortRanges_ByStartLane()
    {
        // Arrange
        var a = LaneRangeFactory.Create(startLane: 27, endLane: 60);
        var b = LaneRangeFactory.Create(startLane: 1, endLane: 22);

        // Act
        var result = LaneConfiguration.Create([a, b]);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Ranges.ElementAt(0).StartLane.ShouldBe(1);
        result.Value.Ranges.ElementAt(1).StartLane.ShouldBe(27);
    }

    #endregion

    [Fact(DisplayName = "Create returns ranges that support Remove, as EF's owned-collection fixup requires")]
    public void Create_ShouldReturnMutableRanges_ForEfFixup()
    {
        // Arrange
        var range = LaneRangeFactory.Create();
        var ranges = (ICollection<LaneRange>)LaneConfiguration.Create([range]).Value.Ranges;

        // Act & Assert
        Should.NotThrow(() => ranges.Remove(range));
    }

    #region TotalPairCount

    [Fact(DisplayName = "TotalPairCount returns pair count for single range")]
    public void TotalPairCount_ShouldReturnRangePairCount_ForSingleRange()
    {
        // Arrange
        var config = LaneConfigurationFactory.Create([LaneRangeFactory.Create(startLane: 1, endLane: 10)]);

        // Act
        var result = config.TotalPairCount;

        // Assert
        result.ShouldBe(5);
    }

    [Fact(DisplayName = "TotalPairCount returns sum of pair counts across all ranges")]
    public void TotalPairCount_ShouldReturnSumOfPairCounts_AcrossAllRanges()
    {
        // Arrange
        var a = LaneRangeFactory.Create(startLane: 1, endLane: 10);   // 5 pairs
        var b = LaneRangeFactory.Create(startLane: 13, endLane: 20);  // 4 pairs
        var config = LaneConfigurationFactory.Create([a, b]);

        // Act
        var result = config.TotalPairCount;

        // Assert
        result.ShouldBe(9);
    }

    #endregion

    #region Record equality

    [Fact(DisplayName = "Two LaneConfigurations with identical ranges are equal")]
    public void Equality_ShouldBeEqual_WhenRangesAreIdentical()
    {
        // Arrange
        var range = LaneRangeFactory.Create();
        var a = LaneConfigurationFactory.Create([range]);
        var b = LaneConfigurationFactory.Create([range]);

        // Act & Assert
        a.ShouldBe(b);
    }

    [Fact(DisplayName = "Two LaneConfigurations with different ranges are not equal")]
    public void Equality_ShouldNotBeEqual_WhenRangesDiffer()
    {
        // Arrange
        var a = LaneConfigurationFactory.Create([LaneRangeFactory.Create(startLane: 1, endLane: 10)]);
        var b = LaneConfigurationFactory.Create([LaneRangeFactory.Create(startLane: 1, endLane: 20)]);

        // Act & Assert
        a.ShouldNotBe(b);
    }

    #endregion

    #region GetHashCode

    [Fact(DisplayName = "GetHashCode returns same value for two configurations with identical ranges")]
    public void GetHashCode_ShouldReturnSameValue_ForIdenticalRanges()
    {
        // Arrange
        var range = LaneRangeFactory.Create(startLane: 1, endLane: 10);
        var a = LaneConfigurationFactory.Create([range]);
        var b = LaneConfigurationFactory.Create([range]);

        // Act & Assert
        a.GetHashCode().ShouldBe(b.GetHashCode());
    }

    [Fact(DisplayName = "GetHashCode returns different values for configurations with different ranges")]
    public void GetHashCode_ShouldReturnDifferentValues_ForDifferentRanges()
    {
        // Arrange
        var a = LaneConfigurationFactory.Create([LaneRangeFactory.Create(startLane: 1, endLane: 10)]);
        var b = LaneConfigurationFactory.Create([LaneRangeFactory.Create(startLane: 1, endLane: 20)]);

        // Act & Assert
        a.GetHashCode().ShouldNotBe(b.GetHashCode());
    }

    #endregion
}