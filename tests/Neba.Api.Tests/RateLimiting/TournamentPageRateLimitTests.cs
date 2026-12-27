using System.Net;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Features.Tournaments.GetTournament;
using Neba.Api.Features.Tournaments.ListEligibleBowlers;
using Neba.Api.Features.Tournaments.ListLaneAssignments;
using Neba.Api.Features.Tournaments.ListSquadScores;
using Neba.Api.Features.Tournaments.ListSquads;
using Neba.Api.Features.Tournaments.StreamTournamentChanges;
using Neba.Api.LiveUpdates;
using Neba.TestFactory.Attributes;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.RateLimiting;

[IntegrationTest]
[Component("Api.RateLimiting")]
public sealed class TournamentPageRateLimitTests
{
    // A full bowling center behind one address opens the page within a minute.
    private const int VisitorsAtOneCenter = 200;

    private const string TournamentId = "01JX0000000000000000000001";

    [Theory(DisplayName = "By default 200 requests from one address should pass")]
    [InlineData("/tournaments/" + TournamentId, TestDisplayName = "Tournament")]
    [InlineData("/tournaments/" + TournamentId + "/eligible-bowlers", TestDisplayName = "Eligible bowlers")]
    [InlineData("/tournaments/" + TournamentId + "/lane-assignments", TestDisplayName = "Lane assignments")]
    [InlineData("/tournaments/" + TournamentId + "/squad-scores", TestDisplayName = "Squad scores")]
    [InlineData("/tournaments/" + TournamentId + "/squads", TestDisplayName = "Squads")]
    [InlineData("/tournaments/" + TournamentId + "/changes", TestDisplayName = "Change stream")]
    public async Task TournamentPageRoute_ShouldAllowAFullCenter_WithTheDefaultLimit(string route)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var host = await StartAsync(policySettingPrefix: null);
        var uri = new Uri(route, UriKind.Relative);
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var visitor = 0; visitor < VisitorsAtOneCenter; visitor++)
        {
            using var response = await host.Client.GetAsync(uri, ct);
            statuses.Add(response.StatusCode);
        }

        await host.StopAsync();

        // Assert
        statuses.ShouldAllBe(status => status == HttpStatusCode.NotFound);
    }

    [Theory(DisplayName = "The tournament page's own limit should apply in place of the public one")]
    [InlineData("/tournaments/" + TournamentId, TestDisplayName = "Tournament")]
    [InlineData("/tournaments/" + TournamentId + "/eligible-bowlers", TestDisplayName = "Eligible bowlers")]
    [InlineData("/tournaments/" + TournamentId + "/lane-assignments", TestDisplayName = "Lane assignments")]
    [InlineData("/tournaments/" + TournamentId + "/squad-scores", TestDisplayName = "Squad scores")]
    [InlineData("/tournaments/" + TournamentId + "/squads", TestDisplayName = "Squads")]
    [InlineData("/tournaments/" + TournamentId + "/changes", TestDisplayName = "Change stream")]
    public async Task TournamentPageRoute_ShouldReturn429_WhenItsOwnLimitIsExceeded(string route)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var host = await StartAsync("TournamentPage");
        var uri = new Uri(route, UriKind.Relative);
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= RateLimitedEndpointHost.PermitLimit; attempt++)
        {
            using var response = await host.Client.GetAsync(uri, ct);
            statuses.Add(response.StatusCode);
        }

        await host.StopAsync();

        // Assert
        statuses.ShouldBe([HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.TooManyRequests]);
    }

    private static Task<RateLimitedEndpointHost> StartAsync(string? policySettingPrefix)
    {
        var tournament = new Mock<NebaMessaging.IQueryHandler<GetTournamentQuery, ErrorOr<TournamentDetailDto>>>(
            MockBehavior.Strict);
        tournament
            .Setup(h => h.HandleAsync(It.IsAny<GetTournamentQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var eligible = new Mock<NebaMessaging.IQueryHandler<ListEligibleBowlersQuery, ErrorOr<EligibleBowlersDto>>>(
            MockBehavior.Strict);
        eligible
            .Setup(h => h.HandleAsync(It.IsAny<ListEligibleBowlersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var lanes = new Mock<NebaMessaging.IQueryHandler<ListLaneAssignmentsQuery, ErrorOr<LaneAssignmentsDto>>>(
            MockBehavior.Strict);
        lanes
            .Setup(h => h.HandleAsync(It.IsAny<ListLaneAssignmentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var scores = new Mock<NebaMessaging.IQueryHandler<ListSquadScoresQuery, ErrorOr<SquadScoresDto>>>(
            MockBehavior.Strict);
        scores
            .Setup(h => h.HandleAsync(It.IsAny<ListSquadScoresQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var squads = new Mock<NebaMessaging.IQueryHandler<ListSquadsQuery, ErrorOr<IReadOnlyCollection<SquadDto>>>>(
            MockBehavior.Strict);
        squads
            .Setup(h => h.HandleAsync(It.IsAny<ListSquadsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var exists = new Mock<NebaMessaging.IQueryHandler<TournamentExistsQuery, bool>>(MockBehavior.Strict);
        exists
            .Setup(h => h.HandleAsync(It.IsAny<TournamentExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        return RateLimitedEndpointHost.StartAsync(
            policySettingPrefix,
            services => services
                .AddSingleton(tournament.Object)
                .AddSingleton(eligible.Object)
                .AddSingleton(lanes.Object)
                .AddSingleton(scores.Object)
                .AddSingleton(squads.Object)
                .AddSingleton(exists.Object)
                .AddSingleton(new LiveUpdateHub())
                .AddSingleton(TimeProvider.System),
            typeof(GetTournamentEndpoint),
            typeof(GetTournamentRequestValidator),
            typeof(ListEligibleBowlersEndpoint),
            typeof(ListEligibleBowlersRequestValidator),
            typeof(ListLaneAssignmentsEndpoint),
            typeof(ListLaneAssignmentsRequestValidator),
            typeof(ListSquadScoresEndpoint),
            typeof(ListSquadScoresRequestValidator),
            typeof(ListSquadsEndpoint),
            typeof(ListSquadsRequestValidator),
            typeof(StreamTournamentChangesEndpoint),
            typeof(StreamTournamentChangesRequestValidator));
    }
}