using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.Domain;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerSsnTests
{
    [Fact(DisplayName = "Create should keep the bowler id and the encrypted value")]
    public void Create_ShouldKeepBowlerIdAndValue()
    {
        // Arrange
        var bowlerId = BowlerId.New();
        var value = BowlerSsnFactory.CreateValue();

        // Act
        var bowlerSsn = BowlerSsn.Create(bowlerId, value);

        // Assert
        bowlerSsn.BowlerId.ShouldBe(bowlerId);
        bowlerSsn.Ssn.ShouldBe(value);
    }

    [Fact(DisplayName = "Replace should swap the encrypted value and keep the bowler id")]
    public void Replace_ShouldSwapValue()
    {
        // Arrange
        var bowlerSsn = BowlerSsnFactory.Create();
        var bowlerId = bowlerSsn.BowlerId;
        var replacement = BowlerSsnFactory.CreateValue(ssn: "900000002");

        // Act
        bowlerSsn.Replace(replacement);

        // Assert
        bowlerSsn.Ssn.ShouldBe(replacement);
        bowlerSsn.BowlerId.ShouldBe(bowlerId);
    }

#nullable disable
    [Fact(DisplayName = "Create should throw when the encrypted value is null")]
    public void Create_ShouldThrow_WhenValueIsNull()
    {
        // Arrange

        // Act
        var act = () => BowlerSsn.Create(BowlerId.New(), null);

        // Assert
        act.ShouldThrow<ArgumentNullException>();
    }

    [Fact(DisplayName = "Replace should throw when the encrypted value is null")]
    public void Replace_ShouldThrow_WhenValueIsNull()
    {
        // Arrange
        var bowlerSsn = BowlerSsnFactory.Create();

        // Act
        var act = () => bowlerSsn.Replace(null);

        // Assert
        act.ShouldThrow<ArgumentNullException>();
    }
#nullable enable
}
