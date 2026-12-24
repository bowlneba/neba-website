using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.Domain;

[UnitTest]
[Component("Fines")]
public sealed class FineTournamentFactsTests
{
    [Theory(DisplayName = "A tournament should take fines once started, unless cancelled")]
    [InlineData("Scheduled", -1, "BowlerFine.Tournament.NotStarted")]
    [InlineData("Scheduled", 0, null)]
    [InlineData("Scheduled", 1, null)]
    [InlineData("Truncated", -1, "BowlerFine.Tournament.NotStarted")]
    [InlineData("Truncated", 0, null)]
    [InlineData("Truncated", 1, null)]
    [InlineData("Completed", -1, "BowlerFine.Tournament.NotStarted")]
    [InlineData("Completed", 0, null)]
    [InlineData("Completed", 1, null)]
    [InlineData("Cancelled", -1, "BowlerFine.Tournament.Cancelled")]
    [InlineData("Cancelled", 0, "BowlerFine.Tournament.Cancelled")]
    [InlineData("Cancelled", 1, "BowlerFine.Tournament.Cancelled")]
    public void EnsureTakesFines_ShouldFollowStatusAndStartDate(string status, int daysFromStart, string? expected)
    {
        // Arrange
        var facts = FineTournamentFactsFactory.Create(status: TournamentStatus.FromName(status));

        // Act
        var result = facts.EnsureTakesFines(facts.StartDate.AddDays(daysFromStart));

        // Assert
        (result.IsError ? result.FirstError.Code : null).ShouldBe(expected);
    }

    [Theory(DisplayName = "A tournament should take payments as it takes fines, but not once complete")]
    [InlineData("Scheduled", -1, "BowlerFine.Tournament.NotStarted")]
    [InlineData("Scheduled", 0, null)]
    [InlineData("Scheduled", 1, null)]
    [InlineData("Truncated", -1, "BowlerFine.Tournament.NotStarted")]
    [InlineData("Truncated", 0, null)]
    [InlineData("Truncated", 1, null)]
    [InlineData("Completed", -1, "BowlerFine.Tournament.Complete")]
    [InlineData("Completed", 0, "BowlerFine.Tournament.Complete")]
    [InlineData("Completed", 1, "BowlerFine.Tournament.Complete")]
    [InlineData("Cancelled", -1, "BowlerFine.Tournament.Cancelled")]
    [InlineData("Cancelled", 0, "BowlerFine.Tournament.Cancelled")]
    [InlineData("Cancelled", 1, "BowlerFine.Tournament.Cancelled")]
    public void EnsureTakesPayments_ShouldFollowStatusAndStartDate(string status, int daysFromStart, string? expected)
    {
        // Arrange
        var facts = FineTournamentFactsFactory.Create(status: TournamentStatus.FromName(status));

        // Act
        var result = facts.EnsureTakesPayments(facts.StartDate.AddDays(daysFromStart));

        // Assert
        (result.IsError ? result.FirstError.Code : null).ShouldBe(expected);
    }

    [Fact(DisplayName = "A squad from another tournament should be refused")]
    public void EnsureHasSquad_ShouldRefuse_WhenSquadIsElsewhere()
    {
        // Arrange
        var facts = FineTournamentFactsFactory.Create();

        // Act
        var result = facts.EnsureHasSquad(SquadId.New());

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.SquadNotInTournament);
    }

    [Fact(DisplayName = "No squad and one of its own squads should both be accepted")]
    public void EnsureHasSquad_ShouldSucceed_WhenNoneOrItsOwn()
    {
        // Arrange
        var facts = FineTournamentFactsFactory.Create();

        // Act
        var none = facts.EnsureHasSquad(null);
        var own = facts.EnsureHasSquad(facts.SquadIds.First());

        // Assert
        none.IsError.ShouldBeFalse();
        own.IsError.ShouldBeFalse();
    }
}
