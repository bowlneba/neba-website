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
                    RegistrationViewModelFactory.Create(registrationId: "a", boughtMembership: true, hallOfFame: true),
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

    [Fact(DisplayName = "Each side cut should count its paid bowlers, in priority order")]
    public void Render_ShouldCountEachSideCut_WhenTheyAreSeparate()
    {
        // Arrange
        var lanes = SideCutSquad(
            SquadSideCutViewModelFactory.Create(name: "Senior", priority: 2, displayOrder: 3),
            SquadSideCutViewModelFactory.Create(name: "Women", priority: 1, displayOrder: 1));

        // Act
        var cut = _ctx.Render<SquadCounts>(parameters => parameters.Add(counts => counts.Lanes, lanes));

        // Assert
        Counts(cut).Skip(5).ShouldBe([("Women", "1"), ("Senior", "2"), ("Side cut unknown", "1"), ("Paid Hall of Famers", "0")]);
    }

    [Fact(DisplayName = "Combined side cuts should show one total with each part, in display order")]
    public void Render_ShouldTotalCombinedSideCuts()
    {
        // Arrange
        var lanes = SideCutSquad(
            SquadSideCutViewModelFactory.Create(name: "Senior", priority: 1, displayOrder: 3),
            SquadSideCutViewModelFactory.Create(name: "Women", priority: 1, displayOrder: 1));

        // Act
        var cut = _ctx.Render<SquadCounts>(parameters => parameters.Add(counts => counts.Lanes, lanes));

        // Assert
        Counts(cut).ShouldContain(("Combined", "3"));
        cut.FindAll("dd.parts > span").Select(part => part.TextContent).ShouldBe(["Women 1", "Senior 2"]);
    }

    private static SquadLanesViewModel SideCutSquad(params SquadSideCutViewModel[] sideCuts)
        => SquadLanesViewModelFactory.Create(
            sideCuts: sideCuts,
            pairs:
            [
                LanePairViewModelFactory.Create(bowlers:
                [
                    RegistrationViewModelFactory.Create(registrationId: "a", sideCutName: "Women"),
                    RegistrationViewModelFactory.Create(registrationId: "b", sideCutName: "Senior"),
                    RegistrationViewModelFactory.Create(registrationId: "c", sideCutName: "Senior"),
                    // A reservation counts in no side cut.
                    RegistrationViewModelFactory.Create(registrationId: "d", isPaid: false, sideCutName: "Senior"),
                    RegistrationViewModelFactory.Create(registrationId: "e", sideCutUnknown: true),
                    RegistrationViewModelFactory.Create(registrationId: "f", isPaid: false, sideCutUnknown: true)
                ])
            ]);

    private static IEnumerable<(string, string)> Counts(IRenderedComponent<SquadCounts> cut)
        => cut.FindAll("dl > div").Select(item => (item.QuerySelector("dt")!.TextContent, item.QuerySelector("dd")!.TextContent));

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