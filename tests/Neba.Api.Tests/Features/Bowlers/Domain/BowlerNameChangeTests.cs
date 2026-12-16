using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.Domain;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerNameChangeTests
{
    [Fact(DisplayName = "A name change should replace the legal name and nickname")]
    public void ChangeName_ShouldReplaceNameAndNickname()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create(nickname: "Johnny"));

        // Act
        var changed = bowler.ChangeName(NameFactory.Create("Jonathan", "Doe", nickname: "Jon"));

        // Assert
        changed.ShouldBeTrue();
        bowler.Name.FirstName.ShouldBe("Jonathan");
        bowler.Name.Nickname.ShouldBe("Jon");
    }

    [Fact(DisplayName = "The same name should change nothing")]
    public void ChangeName_ShouldReturnFalse_WhenEqual()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create(nickname: "Johnny"));

        // Act
        var changed = bowler.ChangeName(NameFactory.Create(nickname: "Johnny"));

        // Assert
        changed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A change of case alone should be saved")]
    public void ChangeName_ShouldReturnTrue_WhenOnlyCaseChanges()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create(lastName: "Mcdonald"));

        // Act
        var changed = bowler.ChangeName(NameFactory.Create(lastName: "McDonald"));

        // Assert
        changed.ShouldBeTrue();
        bowler.Name.LastName.ShouldBe("McDonald");
    }
}