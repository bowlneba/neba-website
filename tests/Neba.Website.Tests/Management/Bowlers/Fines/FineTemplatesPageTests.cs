using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.ListFineTemplates;
using Neba.Api.Contracts.Fines.UpdateFineTemplate;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management.Bowlers.Fines;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;

namespace Neba.Website.Tests.Management.Bowlers.Fines;

[UnitTest]
[Component("Website.Management.Fines")]
public sealed class FineTemplatesPageTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly Mock<IFinesApi> _api = new(MockBehavior.Strict);
    private readonly ApiResponses _responses = new();
    private readonly ToastService _toasts = new();
    private readonly BunitAuthorizationContext _authorization;
    private int _loads;

    public FineTemplatesPageTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authorization = _ctx.AddAuthorization();
        _authorization.SetAuthorized("staff@example.com");
        May(Permissions.CreateFineTemplates, Permissions.EditFineTemplates, Permissions.DeleteFineTemplates);

        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(_toasts);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(sp => new ApiExecutor(
            stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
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

    private void SetupList(params FineTemplateResponse[] templates)
        => _api.Setup(x => x.ListFineTemplatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                _loads++;
                return _responses.Ok(new CollectionResponse<FineTemplateResponse> { Items = templates });
            });

    private static Task PressAsync(IRenderedComponent<FineTemplatesPage> cut, string text)
        => cut.FindAll("button").First(button => button.FirstChild!.TextContent.Trim() == text).ClickAsync();

    private static IEnumerable<string> ButtonsOf(IRenderedComponent<FineTemplatesPage> cut)
        => cut.FindAll(".fine-row .fine-button").Select(button => button.FirstChild!.TextContent.Trim());

    [Fact(DisplayName = "Fines in use and retired fines should be listed apart")]
    public void Render_ShouldSplitByRetired()
    {
        // Arrange
        SetupList(
            FineTemplateResponseFactory.Create(id: "a", name: "Zebra"),
            FineTemplateResponseFactory.Create(id: "b", name: "Alpha"),
            FineTemplateResponseFactory.Create(id: "c", name: "Old", isRetired: true));

        // Act
        var cut = _ctx.Render<FineTemplatesPage>();

        // Assert
        cut.FindAll(".fine-row-title").Select(title => title.TextContent).ShouldBe(["Alpha", "Zebra", "Old"]);
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["In use", "Retired"]);
    }

    [Theory(DisplayName = "Buttons should follow the permissions")]
    [InlineData(false, false, "", TestDisplayName = "view only")]
    [InlineData(true, false, "Edit,Retire", TestDisplayName = "edit")]
    [InlineData(false, true, "Delete", TestDisplayName = "delete")]
    public void Buttons_ShouldFollowPermissions(bool mayEdit, bool mayDelete, string expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(expected);
        May([Permissions.ViewFines,
            .. mayEdit ? [Permissions.EditFineTemplates] : Array.Empty<Permissions>(),
            .. mayDelete ? [Permissions.DeleteFineTemplates] : Array.Empty<Permissions>()]);
        SetupList(FineTemplateResponseFactory.Create());

        // Act
        var cut = _ctx.Render<FineTemplatesPage>();

        // Assert
        ButtonsOf(cut).ShouldBe(expected.Split(',', StringSplitOptions.RemoveEmptyEntries));
        cut.FindAll("button").ShouldNotContain(button => button.TextContent == "Add a fine");
    }

    [Fact(DisplayName = "Delete should be off with its reason for a fine that has been given")]
    public async Task Delete_ShouldBeOff_WhenGiven()
    {
        // Arrange
        SetupList(FineTemplateResponseFactory.Create(hasBeenGiven: true));
        var cut = _ctx.Render<FineTemplatesPage>();

        // Act
        await PressAsync(cut, "Delete");

        // Assert
        cut.FindAll(".confirm-action-modal-confirm").ShouldBeEmpty();
        var button = cut.FindAll(".fine-row .fine-button")[^1];
        button.GetAttribute("aria-describedby").ShouldBe("why-no-delete");
        cut.Find("#why-no-delete").TextContent.ShouldContain("Retire it instead.");
    }

    [Theory(DisplayName = "Retire and bring back should send the other state and load again")]
    [InlineData(false, "Retire", TestDisplayName = "retire")]
    [InlineData(true, "Bring back", TestDisplayName = "bring back")]
    public async Task SetRetired_ShouldSendAndReload(bool isRetired, string button)
    {
        // Arrange
        SetupList(FineTemplateResponseFactory.Create(isRetired: isRetired, version: 7));
        UpdateFineTemplateRequest? sent = null;
        _api.Setup(x => x.UpdateFineTemplateAsync(
                FineTemplateResponseFactory.ValidId, It.IsAny<UpdateFineTemplateRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, UpdateFineTemplateRequest, CancellationToken>((_, request, _) => sent = request)
            .ReturnsAsync(_responses.Accepted());
        var cut = _ctx.Render<FineTemplatesPage>();

        // Act
        await PressAsync(cut, button);

        // Assert
        sent.ShouldNotBeNull();
        sent.IsRetired.ShouldBe(!isRetired);
        sent.Version.ShouldBe(7u);
        _loads.ShouldBe(2);
    }

    [Fact(DisplayName = "A retire that finishes late should leave an open dialog alone")]
    public async Task SetRetired_ShouldKeepOpenDialog_WhenSaveFinishes()
    {
        // Arrange
        SetupList(FineTemplateResponseFactory.Create());
        var save = new TaskCompletionSource<IApiResponse>();
        _api.Setup(x => x.UpdateFineTemplateAsync(
                FineTemplateResponseFactory.ValidId, It.IsAny<UpdateFineTemplateRequest>(), It.IsAny<CancellationToken>()))
            .Returns(save.Task);
        var cut = _ctx.Render<FineTemplatesPage>();
        var retiring = PressAsync(cut, "Retire");
        await PressAsync(cut, "Add a fine");

        // Act
        save.SetResult(_responses.Accepted());
        await retiring;

        // Assert
        await cut.WaitForAssertionAsync(() => _loads.ShouldBe(2));
        cut.FindComponents<FineTemplateModal>().ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Deleting should ask first, then delete and load again")]
    public async Task Delete_ShouldSendAndReload()
    {
        // Arrange
        SetupList(FineTemplateResponseFactory.Create());
        _api.Setup(x => x.DeleteFineTemplateAsync(FineTemplateResponseFactory.ValidId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Accepted());
        var cut = _ctx.Render<FineTemplatesPage>();
        await PressAsync(cut, "Delete");

        // Act
        await cut.Find(".confirm-action-modal-confirm").ClickAsync();

        // Assert
        _loads.ShouldBe(2);
        cut.FindAll(".confirm-action-modal-confirm").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A failed load should offer to try again")]
    public void Render_ShouldOfferRetry_WhenLoadFails()
    {
        // Arrange
        _api.Setup(x => x.ListFineTemplatesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Failed<CollectionResponse<FineTemplateResponse>>(HttpStatusCode.BadRequest));

        // Act
        var cut = _ctx.Render<FineTemplatesPage>();

        // Assert
        cut.Find(".mgmt-state").TextContent.ShouldContain("could not be loaded");
    }
}