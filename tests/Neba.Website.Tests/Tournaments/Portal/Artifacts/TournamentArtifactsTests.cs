using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Fines;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Artifacts;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Tournaments.Portal.Artifacts;

[UnitTest]
[Component("Website.Tournaments.Artifacts")]
public sealed class TournamentArtifactsTests : IDisposable
{
    private const string TournamentId = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentArtifactsApi> _api = new(MockBehavior.Strict);
    private readonly Mock<ITournamentsApi> _tournamentsApi = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();
    private readonly BunitAuthorizationContext _authorization;
    private int _loads;

    public TournamentArtifactsTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authorization = _ctx.AddAuthorization();
        _authorization.SetAuthorized("staff@example.com");
        May(Permissions.ViewTournamentArtifacts, Permissions.UploadTournamentArtifacts,
            Permissions.EditTournamentArtifacts, Permissions.DeleteTournamentArtifacts);

        _ctx.Services.AddLogging();
        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(_tournamentsApi.Object);
        _ctx.Services.AddSingleton(_toasts);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddScoped<PortalTournamentLoader>();
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toasts.Dispose();
        _responses.Dispose();
    }

    private void May(params Permissions[] permissions)
    {
        _authorization.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);
        _authorization.SetPolicies([.. permissions.Select(permission => permission.PolicyName)]);
    }

    private void Setup(params TournamentArtifactResponse[] artifacts)
    {
        _tournamentsApi.Setup(x => x.GetTournamentAsync(TournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(TournamentDetailResponseFactory.Create()));
        _tournamentsApi.Setup(x => x.ListSquadsAsync(TournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<SquadResponse> { Items = [SquadResponseFactory.Create()] }));
        _api.Setup(x => x.ListTournamentArtifactsAsync(TournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                _loads++;
                return _responses.Ok(new CollectionResponse<TournamentArtifactResponse> { Items = artifacts });
            });
    }

    private IRenderedComponent<TournamentArtifacts> Render()
        => _ctx.Render<TournamentArtifacts>(parameters => parameters.Add(c => c.Id, TournamentId));

    private static string[] Buttons(IRenderedComponent<TournamentArtifacts> cut)
        => [.. cut.FindAll("button.neba-btn").Select(button => button.TextContent.Trim())];

    [Fact(DisplayName = "Each artifact should show its link, badges and details")]
    public void Render_ShouldShowRowsWithBadges()
    {
        // Arrange
        var squad = SquadResponseFactory.Create();
        Setup(
            TournamentArtifactResponseFactory.Create(id: "one", name: "Cut sheet", squadId: squad.SquadId, addedBy: "pat@bowlneba.com"),
            TournamentArtifactResponseFactory.Create(id: "two", name: "USBC report", audience: ArtifactAudienceNames.StaffOnly,
                category: ArtifactCategoryNames.Usbc));

        // Act
        var cut = Render();

        // Assert
        var rows = cut.FindAll(".artifacts-row");
        rows.Count.ShouldBe(2);
        rows[0].QuerySelector("a")!.GetAttribute("href").ShouldEndWith("/artifacts/one/file");
        rows[0].QuerySelector("a")!.GetAttribute("target").ShouldBe("_blank");
        rows[0].QuerySelectorAll(".artifacts-badge").ShouldHaveSingleItem().TextContent.ShouldContain("M");
        rows[0].QuerySelector(".artifacts-detail")!.TextContent
            .ShouldBe("Results. PDF, 312 KB. Added Dec 1, 2026 by pat@bowlneba.com.");
        rows[1].QuerySelector(".artifacts-badge--staff")!.TextContent.ShouldContain("Staff only");
        rows[1].QuerySelector(".artifacts-detail")!.TextContent.ShouldBe("USBC. PDF, 312 KB. Added Dec 1, 2026.");
    }

    [Fact(DisplayName = "An empty list should say so and still offer Upload")]
    public void Render_ShouldSayEmpty_WhenThereAreNoArtifacts()
    {
        // Arrange
        Setup();

        // Act
        var cut = Render();

        // Assert
        cut.Find(".artifacts-empty").TextContent.ShouldBe("No artifacts yet.");
        Buttons(cut).ShouldBe(["Upload"]);
    }

    [Theory(DisplayName = "Buttons should follow the permissions")]
    [InlineData(null, "", TestDisplayName = "view only")]
    [InlineData("Tournaments.UploadArtifacts", "Upload", TestDisplayName = "upload")]
    [InlineData("Tournaments.EditArtifacts", "Edit", TestDisplayName = "edit")]
    [InlineData("Tournaments.DeleteArtifacts", "Delete", TestDisplayName = "delete")]
    public void Buttons_ShouldFollowPermissions(string? permission, string expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(expected);
        May([Permissions.ViewTournamentArtifacts, .. Permissions.List.Where(candidate => candidate.Value == permission)]);
        Setup(TournamentArtifactResponseFactory.Create());

        // Act
        var cut = Render();

        // Assert
        Buttons(cut).ShouldBe(expected.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact(DisplayName = "A failed load should say so, show no rows and offer to try again")]
    public async Task Load_ShouldOfferToTryAgain()
    {
        // Arrange
        Setup(TournamentArtifactResponseFactory.Create());
        _api.SetupSequence(x => x.ListTournamentArtifactsAsync(TournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<CollectionResponse<TournamentArtifactResponse>>(HttpStatusCode.BadRequest))
            .ReturnsAsync(_responses.Ok(new CollectionResponse<TournamentArtifactResponse> { Items = [] }));
        var cut = Render();
        var alert = cut.Find("[role=alert] p").TextContent;

        // Act
        await cut.Find("[role=alert] button").ClickAsync();

        // Assert
        alert.ShouldBe("The artifacts could not be loaded.");
        cut.Find(".artifacts-empty").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Uploading should send the file for this tournament and load again")]
    public async Task Upload_ShouldAddAndReload()
    {
        // Arrange
        Setup();
        var request = AddTournamentArtifactRequestFactory.Create(tournamentId: TournamentId);
        AddTournamentArtifactRequest? sent = null;
        _api.Setup(x => x.AddTournamentArtifactAsync(TournamentId, It.IsAny<AddTournamentArtifactRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, AddTournamentArtifactRequest added, CancellationToken _) => sent = added)
            .ReturnsAsync(_responses.Ok(new AddedTournamentArtifactResponse { Id = "new" }));
        var cut = Render();
        await cut.Find("button.neba-btn-primary").ClickAsync();

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<ArtifactFormModal>().Instance.OnSaveAsync(new(request.Artifact, request.File)));

        // Assert
        sent.ShouldBe(request);
        _loads.ShouldBe(2);
        cut.FindComponents<ArtifactFormModal>().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Editing should send the changes and load again")]
    public async Task Edit_ShouldSendAndReload()
    {
        // Arrange
        Setup(TournamentArtifactResponseFactory.Create());
        var id = TournamentArtifactIds.ValidArtifactId;
        var input = TournamentArtifactInputFactory.Create(name: "Renamed");
        EditTournamentArtifactRequest? sent = null;
        _api.Setup(x => x.EditTournamentArtifactAsync(TournamentId, id, It.IsAny<EditTournamentArtifactRequest>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string _, EditTournamentArtifactRequest edited, CancellationToken _) => sent = edited)
            .ReturnsAsync(_responses.Accepted());
        var cut = Render();
        await cut.Find(".artifacts-actions .neba-btn-secondary").ClickAsync();

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<ArtifactFormModal>().Instance.OnSaveAsync(new(input, null)));

        // Assert
        sent.ShouldBe(new EditTournamentArtifactRequest { TournamentId = TournamentId, ArtifactId = id, Artifact = input });
        _loads.ShouldBe(2);
    }

    [Fact(DisplayName = "Deleting should ask first, then delete and load again")]
    public async Task Delete_ShouldAskThenDelete()
    {
        // Arrange
        Setup(TournamentArtifactResponseFactory.Create());
        _api.Setup(x => x.DeleteTournamentArtifactAsync(TournamentId, TournamentArtifactIds.ValidArtifactId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Accepted());
        var cut = Render();
        await cut.Find(".artifacts-actions .neba-btn-danger").ClickAsync();
        var message = cut.FindComponent<ConfirmFineModal>().Instance.Message;

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<ConfirmFineModal>().Instance.OnConfirmAsync());

        // Assert
        message.ShouldBe("\"Cut sheet\" and its file are removed. This cannot be undone.");
        cut.FindComponents<ConfirmFineModal>().ShouldBeEmpty();
        _loads.ShouldBe(2);
    }
}
