using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain.SquadCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class SquadCutCalculatorFactoryTests
{
    [Fact(DisplayName = "For returns the individual calculator for a one-bowler type")]
    public void For_ShouldReturnIndividualCalculator_WhenTeamSizeIsOne()
    {
        // Arrange

        // Act
        var calculator = SquadCutCalculatorFactory.For(TournamentType.Senior);

        // Assert
        calculator.ShouldBeOfType<IndividualSquadCutCalculator>();
    }

    [Fact(DisplayName = "For throws for a team type")]
    public void For_ShouldThrow_WhenTypeIsTeam()
    {
        // Arrange

        // Act
        static void Act() => SquadCutCalculatorFactory.For(TournamentType.Doubles);

        // Assert
        Should.Throw<NotSupportedException>(Act);
    }
}