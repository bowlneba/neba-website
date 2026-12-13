using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.Domain;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerLegalNameTests
{
    [Fact(DisplayName = "A legal name change should keep the nickname")]
    public void ChangeLegalName_ShouldKeepNickname()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create(nickname: "Johnny"));

        // Act
        var changed = bowler.ChangeLegalName(NameFactory.Create("Jonathan", "Doe"));

        // Assert
        changed.ShouldBeTrue();
        bowler.Name.FirstName.ShouldBe("Jonathan");
        bowler.Name.Nickname.ShouldBe("Johnny");
    }

    [Fact(DisplayName = "The same legal name should change nothing")]
    public void ChangeLegalName_ShouldReturnFalse_WhenEqual()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create(nickname: "Johnny"));

        // Act
        var changed = bowler.ChangeLegalName(NameFactory.Create());

        // Assert
        changed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A change of case alone should be saved")]
    public void ChangeLegalName_ShouldReturnTrue_WhenOnlyCaseChanges()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create(lastName: "Mcdonald"));

        // Act
        var changed = bowler.ChangeLegalName(NameFactory.Create(lastName: "McDonald"));

        // Assert
        changed.ShouldBeTrue();
        bowler.Name.LastName.ShouldBe("McDonald");
    }
}
