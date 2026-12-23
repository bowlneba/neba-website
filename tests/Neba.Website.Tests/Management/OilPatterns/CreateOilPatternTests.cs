using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.CreateOilPattern;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments;
using Neba.Website.Tests.TestSupport;

using CreateOilPatternPage = Neba.Website.Server.Management.Seasons.OilPatterns.CreateOilPattern;

namespace Neba.Website.Tests.Management.OilPatterns;

[UnitTest]
[Component("Website.Management.OilPatterns")]
public sealed class CreateOilPatternTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly Mock<IOilPatternsApi> _api = new(MockBehavior.Strict);
    private readonly ToastService _toasts = new();
    private readonly OilPatternWarningHandoff _handoff = new();
    private readonly ApiResponses _responses = new();
    private readonly BunitAuthorizationContext _authorization;

    public CreateOilPatternTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authorization = _ctx.AddAuthorization();
        _authorization.SetAuthorized("staff@example.com");
        _authorization.SetPolicies(Permissions.CreateOilPatterns.PolicyName);

        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton(_toasts);
        _ctx.Services.AddSingleton(_handoff);
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toasts.Dispose();
        _responses.Dispose();
    }

    private NavigationManager Navigation => _ctx.Services.GetRequiredService<NavigationManager>();

    private void SetupCreate(Refit.IApiResponse<CreatedOilPatternResponse> response, Action<CreateOilPatternRequest>? sent = null)
        => _api.Setup(x => x.CreateOilPatternAsync(It.IsAny<CreateOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .Callback<CreateOilPatternRequest, CancellationToken>((request, _) => sent?.Invoke(request))
            .ReturnsAsync(response);

    private static async Task SubmitAsync(IRenderedComponent<CreateOilPatternPage> cut, string? kegel = null)
    {
        await cut.Find("#pattern-name").ChangeAsync("Typhoon");
        await cut.Find("#pattern-length").ChangeAsync("40");
        await cut.Find("#pattern-volume").ChangeAsync("24");
        await cut.Find("#pattern-left").ChangeAsync("5");
        await cut.Find("#pattern-right").ChangeAsync("5");

        if (kegel is not null)
        {
            await cut.Find("#pattern-kegel").ChangeAsync(kegel);
        }

        await cut.Find("form").SubmitAsync();
    }

    [Fact(DisplayName = "Someone without Create should see no form")]
    public void Render_ShouldShowNoForm_WithoutCreate()
    {
        // Arrange
        _authorization.SetPolicies();

        // Act
        var cut = _ctx.Render<CreateOilPatternPage>();

        // Assert
        cut.FindAll("form").ShouldBeEmpty();
        cut.Find(".no-access h1").TextContent.ShouldBe("You don't have access to this page");
    }

    [Fact(DisplayName = "Missing required fields should send nothing")]
    public async Task Submit_ShouldSendNothing_WhenFieldsAreMissing()
    {
        // Arrange
        var cut = _ctx.Render<CreateOilPatternPage>();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Markup.ShouldContain("Name is required.");
        _api.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "A Kegel link should be sent as its ID")]
    public async Task Submit_ShouldSendKegelId_WhenGivenALink()
    {
        // Arrange
        var kegelId = Guid.NewGuid();
        CreateOilPatternRequest? request = null;
        SetupCreate(_responses.Ok(CreatedOilPatternResponseFactory.Create()), value => request = value);
        var cut = _ctx.Render<CreateOilPatternPage>();

        // Act
        await SubmitAsync(cut, kegel: "https://patternlibrary.kegel.net/pattern/" + kegelId);

        // Assert
        request!.OilPattern.KegelId.ShouldBe(kegelId);
    }

    [Fact(DisplayName = "Success should hold the warnings and open the pattern")]
    public async Task Submit_ShouldHoldWarningsAndOpenPattern()
    {
        // Arrange
        var warning = OilPatternKegelWarningResponseFactory.Create();
        var created = CreatedOilPatternResponseFactory.Create(warnings: [warning]);
        SetupCreate(_responses.Ok(created));
        var cut = _ctx.Render<CreateOilPatternPage>();

        // Act
        await SubmitAsync(cut);

        // Assert
        Navigation.Uri.ShouldEndWith("/management/oil-patterns/" + created.OilPatternId);
        _handoff.Take(created.OilPatternId).ShouldBe([warning]);
    }

    [Fact(DisplayName = "A refusal should keep the input and show the reason")]
    public async Task Submit_ShouldKeepInput_WhenRefused()
    {
        // Arrange
        const string reason = "A pattern with this Kegel ID is already in the library.";
        SetupCreate(await _responses.ProblemAsync<CreatedOilPatternResponse>(HttpStatusCode.Conflict, reason));
        var cut = _ctx.Render<CreateOilPatternPage>();

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Find(".mgmt-note-bad").TextContent.ShouldContain(reason);
        cut.Find("#pattern-name").GetAttribute("value").ShouldBe("Typhoon");
    }

    [Fact(DisplayName = "An unknown outcome should point to the list")]
    public async Task Submit_ShouldPointToList_WhenOutcomeIsUnknown()
    {
        // Arrange
        SetupCreate(_responses.Failed<CreatedOilPatternResponse>(HttpStatusCode.InternalServerError));
        var cut = _ctx.Render<CreateOilPatternPage>();

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Find(".mgmt-note-bad a").GetAttribute("href").ShouldBe("/management/oil-patterns");
    }

    [Fact(DisplayName = "A save that finishes after the page is left should still be announced")]
    public async Task Submit_ShouldShowToast_WhenPageWasLeft()
    {
        // Arrange
        var answer = new TaskCompletionSource<Refit.IApiResponse<CreatedOilPatternResponse>>();
        _api.Setup(x => x.CreateOilPatternAsync(It.IsAny<CreateOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .Returns(answer.Task);
        var cut = _ctx.Render<CreateOilPatternPage>();
#pragma warning disable CA2025 // Awaited below, before the context goes.
        var submit = SubmitAsync(cut);
#pragma warning restore CA2025
        var before = Navigation.Uri;

        // Act
        await cut.InvokeAsync(() => ((IDisposable)cut.Instance).Dispose());
        answer.SetResult(_responses.Ok(CreatedOilPatternResponseFactory.Create()));
        await submit;

        // Assert
        _toasts.Current!.Title.ShouldBe("Pattern Added");
        Navigation.Uri.ShouldBe(before);
    }
}