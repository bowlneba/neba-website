using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.GetSquadScores;
using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Scores;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Tournaments.Portal.Scores;

[UnitTest]
[Component("Website.Tournaments.Portal.ScoresPage")]
public sealed class ScoresPageTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;
    private const string First = "01JX0000000000000000000811";
    private const string Second = "01JX0000000000000000000812";
    private static readonly DateTimeOffset Nine = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();

    private Func<IApiResponse<GetSquadScoresResponse>> _answer;
    private Func<IApiResponse<CollectionResponse<SquadResponse>>> _squads;
    private string _status = "Scheduled";

    public ScoresPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _answer = () => _responses.Ok(GetSquadScoresResponseFactory.Create(
            SquadStandingsResponseFactory.Create(squadId: First)));
        _squads = () => _responses.Ok(Squads(First, Second));

        _api.Setup(api => api.GetTournamentAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_responses.Ok(TournamentDetailResponseFactory.Create(status: TournamentStatus.FromName(_status)))));
        _api.Setup(api => api.ListSquadsAsync(Id, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_squads()));
        // Each squad has its own setup, so that reading the wrong one fails.
        _api.Setup(api => api.GetSquadScoresAsync(Id, First, It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_answer()));

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetAuthorized("staff@example.com");
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(Nine));
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddScoped<PortalTournamentLoader>();
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _responses.Dispose();
    }

    [Fact(DisplayName = "The page should show the squad's facts, table and print link")]
    public void Render_ShouldShowTheSquad()
    {
        // Arrange

        // Act
        var cut = Render(First);

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Scores");
        cut.Find(".facts").TextContent.ShouldContain("8 entries");
        cut.Find(".facts").TextContent.ShouldContain("Cut score 1000");
        cut.FindAll("table").ShouldHaveSingleItem();
        var print = cut.Find("a[target='_blank']");
        print.GetAttribute("href").ShouldBe($"/tournaments/{Id}/portal/squads/{First}/score-sheet");
        print.TextContent.ShouldContain("Print score sheet");
    }

    [Fact(DisplayName = "Changing squad should show only the new one, even when the first answer comes late")]
    public async Task Render_ShouldDropTheLateAnswer_WhenTheSquadChanges()
    {
        // Arrange
        var late = new TaskCompletionSource<IApiResponse<GetSquadScoresResponse>>();
        _api.Setup(api => api.GetSquadScoresAsync(Id, First, It.IsAny<CancellationToken>()))
            .Returns(late.Task);
        _api.Setup(api => api.GetSquadScoresAsync(Id, Second, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(GetSquadScoresResponseFactory.Create(
                SquadStandingsResponseFactory.Create(squadId: Second, entries: 22))));
        var cut = Render(First);

        // Act
        cut.Render(parameters => parameters.Add(page => page.SquadId, Second));
        await cut.InvokeAsync(() => late.SetResult(_responses.Ok(GetSquadScoresResponseFactory.Create(
            SquadStandingsResponseFactory.Create(squadId: First, entries: 11)))));

        // Assert
        cut.Find(".facts").TextContent.ShouldContain("22 entries");
        cut.Find("a[target='_blank']").GetAttribute("href")!.ShouldContain(Second);
    }

    [Fact(DisplayName = "An address with no squad should go on to the current squad")]
    public void Render_ShouldGoToTheCurrentSquad_WhenNoneIsNamed()
    {
        // Arrange

        // Act
        Render(null);

        // Assert
        _ctx.Services.GetRequiredService<NavigationManager>().Uri
            .ShouldEndWith($"/tournaments/{Id}/portal/squads/{First}/scores");
    }

    [Fact(DisplayName = "A load that ends after the person left should not pull them back")]
    public void Render_ShouldNotRedirect_WhenThePathHasChanged()
    {
        // Arrange
        var navigation = _ctx.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/news");

        // Act
        _ctx.Render<ScoresPage>(parameters => parameters.Add(page => page.Id, Id));

        // Assert
        navigation.Uri.ShouldEndWith("/news");
    }

    [Theory(DisplayName = "A tournament that shows no scores should say why, with no print link")]
    [InlineData("Cancelled", "This tournament was cancelled, so it has no scores.", TestDisplayName = "Cancelled")]
    [InlineData("Scheduled", "This type of tournament has no squad scores.", TestDisplayName = "Type that shows none")]
    public void Render_ShouldSayWhy_WhenNoScoresShow(string status, string text)
    {
        // Arrange
        _status = status;
        _answer = () => _responses.Ok(GetSquadScoresResponseFactory.Create(hasStandings: false));

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain(text);
        cut.FindAll("a[target='_blank']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A squad with nobody listed should say there are no scores")]
    public void Render_ShouldSayNoScores_WhenSquadIsEmpty()
    {
        // Arrange
        _answer = () => _responses.Ok(GetSquadScoresResponseFactory.Create(
            SquadStandingsResponseFactory.Create(squadId: First, finished: [])));

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain("No scores yet for this squad.");
        cut.FindAll("a[target='_blank']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A squad where nobody has every game should say there is no cut line")]
    public void Render_ShouldSayPartlyImported()
    {
        // Arrange
        _answer = () => _responses.Ok(GetSquadScoresResponseFactory.Create(SquadStandingsResponseFactory.Create(
            squadId: First,
            hasCut: false,
            isPartlyImported: true,
            finished: [SquadScoreRowResponseFactory.Create(games: [200, null, null, null, null])])));

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain("Not every game is in yet, so there is no cut line.");
        cut.Markup.ShouldNotContain("This tournament has no cut ratio");
    }

    [Fact(DisplayName = "A tournament with no cut ratio should say so")]
    public void Render_ShouldSayNoCutRatio()
    {
        // Arrange
        _answer = () => _responses.Ok(GetSquadScoresResponseFactory.Create(
            SquadStandingsResponseFactory.Create(squadId: First, hasCut: false)));

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain("This tournament has no cut ratio, so no cut line shows.");
    }

    [Fact(DisplayName = "A tie should name how many advance")]
    public void Render_ShouldShowTie()
    {
        // Arrange
        _answer = () => _responses.Ok(GetSquadScoresResponseFactory.Create(
            SquadStandingsResponseFactory.Create(squadId: First, spots: 1, advancing: 2)));

        // Act
        var cut = Render(First);

        // Assert
        cut.Find(".facts").TextContent.ShouldContain("2 advance (tie)");
    }

    [Fact(DisplayName = "With no squads the page should say so")]
    public void Render_ShouldSayNoSquads()
    {
        // Arrange
        _squads = () => _responses.Ok(Squads());

        // Act
        var cut = Render(null);

        // Assert
        cut.Markup.ShouldContain("This tournament has no squads yet.");
    }

    [Fact(DisplayName = "A squad of another tournament should say so, with a link to the current one")]
    public void Render_ShouldSayUnknownSquad()
    {
        // Arrange

        // Act
        var cut = Render("01JX0000000000000000000999");

        // Assert
        cut.Markup.ShouldContain("That squad is not in this tournament.");
        cut.FindAll("a").ShouldContain(link => link.GetAttribute("href") == $"/tournaments/{Id}/portal/scores");
    }

    [Theory(DisplayName = "A refused or missing read should say so, with no scores on the screen")]
    [InlineData(HttpStatusCode.Forbidden, "You no longer have access to these scores.", TestDisplayName = "403")]
    [InlineData(HttpStatusCode.NotFound, "That squad is not in this tournament.", TestDisplayName = "404")]
    public void Render_ShouldHideScores_WhenReadIsRefused(HttpStatusCode status, string text)
    {
        // Arrange
        _answer = () => _responses.Failed<GetSquadScoresResponse>(status);

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain(text);
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed read should offer to try again, and then show the squad")]
    public async Task TryAgain_ShouldShowTheSquad_WhenTheSecondReadWorks()
    {
        // Arrange
        var works = _answer;
        _answer = () => _responses.Failed<GetSquadScoresResponse>(HttpStatusCode.InternalServerError);
        var cut = Render(First);
        cut.Markup.ShouldContain("Unable to Load");
        _answer = works;

        // Act
        await cut.Find("button.neba-btn-secondary").ClickAsync(new());

        // Assert
        cut.FindAll("table").ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A squad list that cannot be loaded should offer to try again")]
    public void Render_ShouldOfferRetry_WhenSquadsCannotBeLoaded()
    {
        // Arrange
        _squads = () => _responses.Failed<CollectionResponse<SquadResponse>>(HttpStatusCode.InternalServerError);

        // Act
        var cut = Render(First);

        // Assert
        cut.Markup.ShouldContain("Unable to Load");
        cut.Find("button.neba-btn-secondary").TextContent.ShouldBe("Try again");
    }

    private IRenderedComponent<ScoresPage> Render(string? squadId)
    {
        if (squadId is null)
        {
            // The page goes on to a squad only from its own address.
            _ctx.Services.GetRequiredService<NavigationManager>().NavigateTo(TournamentAreas.Scores.Href(Id));
        }

        return _ctx.Render<ScoresPage>(parameters => parameters
            .Add(page => page.Id, Id)
            .Add(page => page.SquadId, squadId));
    }

    private static CollectionResponse<SquadResponse> Squads(params string[] ids)
        => new()
        {
            Items = [.. ids.Select((id, index) => SquadResponseFactory.Create(squadId: id, startsAt: Nine.AddHours(index * 4)))]
        };
}