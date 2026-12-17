using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentScholarshipTests
{
    [Fact(DisplayName = "A bowler with no result in the tournament should be not found")]
    public void SetResultScholarship_ShouldReturnNotFound_WhenBowlerHasNoResult()
    {
        // Arrange
        var tournament = TournamentFactory.Create(status: TournamentStatus.Completed);

        // Act
        var result = tournament.SetResultScholarship(BowlerId.New(), isScholarship: true, new DateOnly(2012, 1, 1));

        // Assert
        result.FirstError.ShouldBe(TournamentResultErrors.NotFound);
    }
}
