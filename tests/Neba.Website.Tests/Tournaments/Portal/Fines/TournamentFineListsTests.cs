using Neba.Api.Contracts.Fines;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.Website.Server.Tournaments.Portal.Fines;

namespace Neba.Website.Tests.Tournaments.Portal.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class TournamentFineListsTests
{
    private const string Here = "here";

    [Fact(DisplayName = "A fine in both API lists should show once, and each fine in the right list in order")]
    public void From_ShouldSplitAndOrder()
    {
        // Arrange
        var both = BowlerFineResponseFactory.Create(id: "2", bowlerName: "Baker, Pat", amount: 10m);
        var elsewhere = BowlerFineResponseFactory.Create(id: "3", bowlerName: "adams, Lee", amount: 5m);
        var later = BowlerFineResponseFactory.Create(id: "4", bowlerName: "Baker, Pat", amount: 1m);
        var paidHere = BowlerFineResponseFactory.Create(
            id: "5", amount: 25m, status: FineStatusValues.Paid, paidTournamentId: Here);
        var paidElsewhere = BowlerFineResponseFactory.Create(
            id: "6", amount: 50m, status: FineStatusValues.Paid, paidTournamentId: "other");
        var waived = BowlerFineResponseFactory.Create(id: "7", amount: 75m, status: FineStatusValues.Waived);

        // Act
        var lists = TournamentFineLists.From([later, both, paidHere, paidElsewhere, waived], [both, elsewhere]);

        // Assert
        lists.Unpaid.Select(fine => fine.Id).ShouldBe(["3", "2", "4"]);
        lists.Settled.Select(fine => fine.Id).ShouldBe(["5", "6", "7"]);
        lists.UnpaidTotal.ShouldBe(16m);
        lists.PaidAt(Here).ShouldBe(25m);
    }
}
