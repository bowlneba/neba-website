using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.Website.Tests.Tournaments.Portal.Lanes;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsPage")]
public sealed class SquadCountsTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Counts should come from the list, with Hall of Famers counted only when paid")]
    public void Render_ShouldCountTheSquad()
    {
        // Arrange
        var lanes = SquadLanesViewModelFactory.Create(
            pairs:
            [
                LanePairViewModelFactory.Create(bowlers:
                [
                    RegistrationViewModelFactory.Create(registrationId: "a", hallOfFame: true, boughtMembership: true),
                    RegistrationViewModelFactory.Create(registrationId: "b", isPaid: false, hallOfFame: true),
                    RegistrationViewModelFactory.Create(registrationId: "c", isReentry: true)
                ]),
                LanePairViewModelFactory.Create(firstLane: 13, bowlers: [])
            ],
            noLane: [RegistrationViewModelFactory.Create(registrationId: "d", hasLane: false)]);

        // Act
        var cut = _ctx.Render<SquadCounts>(parameters => parameters.Add(counts => counts.Lanes, lanes));

        // Assert
        cut.FindAll("dl > div").Select(item => (item.QuerySelector("dt")!.TextContent, item.QuerySelector("dd")!.TextContent))
            .ShouldBe(
            [
                ("Paid", "3"), ("Reserved", "1"), ("Re-entries", "1"), ("Memberships", "1"),
                ("Pairs in use", "1 of 2"), ("Paid Hall of Famers", "1")
            ]);
    }

    [Fact(DisplayName = "Pairs in use should have no total when not every pair is known")]
    public void Render_ShouldLeaveOutTheTotal_WhenPairsAreNotAllKnown()
    {
        // Arrange
        var lanes = SquadLanesViewModelFactory.Create(allPairsKnown: false);

        // Act
        var cut = _ctx.Render<SquadCounts>(parameters => parameters.Add(counts => counts.Lanes, lanes));

        // Assert
        cut.FindAll("dd")[4].TextContent.ShouldBe("1");
    }
}