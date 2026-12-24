using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class PortalSquadTests
{
    [Theory(DisplayName = "Squads should be numbered in order and keep the bowling center's clock time, summer and winter")]
    [InlineData("2027-07-10T09:00:00-04:00", "Saturday, 9:00 AM", TestDisplayName = "summer")]
    [InlineData("2027-01-09T09:00:00-05:00", "Saturday, 9:00 AM", TestDisplayName = "winter")]
    public void ListFrom_ShouldNumberAndKeepClockTime(string startsAt, string when)
    {
        // Arrange
        var start = DateTimeOffset.Parse(startsAt, System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var squads = PortalSquad.ListFrom(
        [
            SquadResponseFactory.Create(squadId: "first", startsAt: start),
            SquadResponseFactory.Create(squadId: "second", startsAt: start.AddHours(4))
        ]);

        // Assert
        squads.Select(squad => (squad.Id, squad.Name)).ShouldBe([("first", "Squad 1"), ("second", "Squad 2")]);
        squads[0].When.ShouldBe(when);
    }
}
