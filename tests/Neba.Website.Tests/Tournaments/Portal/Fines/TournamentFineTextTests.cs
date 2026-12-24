using Neba.Api.Contracts.Fines;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Fines;

namespace Neba.Website.Tests.Tournaments.Portal.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class TournamentFineTextTests
{
    private const string Here = "here";

    private static readonly IReadOnlyList<PortalSquad> Squads =
        [PortalSquadFactory.Create(id: "squad", number: 2, startsAt: new DateTime(2027, 1, 9, 10, 0, 0, DateTimeKind.Unspecified))];

    [Theory(DisplayName = "Where a fine was given should name the squad, this tournament or the other one")]
    [InlineData(Here, "squad", "Given on Squad 2, Saturday, 10:00 AM", TestDisplayName = "on a squad")]
    [InlineData(Here, null, "Given here", TestDisplayName = "here")]
    [InlineData("other", null, "Given at January Singles, January 9, 2027", TestDisplayName = "elsewhere")]
    public void Given_ShouldSayWhere(string givenAt, string? squadId, string expected)
    {
        // Arrange
        var fine = BowlerFineResponseFactory.Create(givenTournamentId: givenAt, givenSquadId: squadId);

        // Act
        var text = TournamentFineText.Given(fine, Here, Squads);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "A paid fine should say when and where")]
    [InlineData(Here, "squad", "Paid January 16, 2027, Squad 2", TestDisplayName = "on a squad")]
    [InlineData(Here, null, "Paid January 16, 2027, Finals", TestDisplayName = "in the finals")]
    [InlineData("other", null, "Paid January 16, 2027, at February Doubles", TestDisplayName = "elsewhere")]
    [InlineData(null, null, "Paid January 16, 2027, between tournaments", TestDisplayName = "between tournaments")]
    public void Settled_ShouldSayWhere(string? paidAt, string? squadId, string expected)
    {
        // Arrange
        var fine = BowlerFineResponseFactory.Create(
            status: FineStatusValues.Paid, paidOn: new DateOnly(2027, 1, 16), paidTournamentId: paidAt,
            paidTournamentName: "February Doubles", paidSquadId: squadId);

        // Act
        var text = TournamentFineText.Settled(fine, Here, Squads);

        // Assert
        text.ShouldBe(expected);
    }

    [Fact(DisplayName = "A waived fine should give the reason, and an unpaid one nothing")]
    public void Settled_ShouldGiveTheReason_WhenWaived()
    {
        // Arrange
        var waived = BowlerFineResponseFactory.Create(status: FineStatusValues.Waived, waiveReason: "First time.");

        // Act
        var reason = TournamentFineText.Settled(waived, Here, Squads);
        var unpaid = TournamentFineText.Settled(BowlerFineResponseFactory.Create(), Here, Squads);

        // Assert
        reason.ShouldBe("Waived. First time.");
        unpaid.ShouldBeNull();
    }
}
