using Neba.Api.Contracts;
using Neba.Api.Contracts.Seasons.ListTournamentsInSeason;
using Neba.Api.Features.Tournaments.ListUpcomingTournaments;
using Neba.Api.Tests.TestSupport;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListUpcomingTournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class ListUpcomingTournamentsSummaryTests
{
    [Fact(DisplayName = "Constructor should describe the endpoint and type its 200 response")]
    public void Constructor_ShouldTypeTheResponse_WhenCreated()
    {
        // Arrange & Act
        var summary = new ListUpcomingTournamentsSummary();

        // Assert
        summary.Summary.ShouldNotBeNullOrWhiteSpace();
        summary.Description.ShouldNotBeNullOrWhiteSpace();
        summary.Responses.Keys.ShouldBe([200]);
        summary.ResponseType(200).Type.ShouldBe(typeof(CollectionResponse<SeasonTournamentResponse>));
    }
}