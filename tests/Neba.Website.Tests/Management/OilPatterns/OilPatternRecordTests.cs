using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;
using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

using OilPatternRecordPage = Neba.Website.Server.Management.Seasons.OilPatterns.OilPatternRecord;

namespace Neba.Website.Tests.Management.OilPatterns;

[UnitTest]
[Component("Website.Management.OilPatterns")]
public sealed class OilPatternRecordTests : IDisposable
{
    private const string Id = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E";
    private const string StaleReason = "Someone else changed this pattern. Reload it and try again.";
    private const string TakenReason = "A pattern with this Kegel ID already exists.";
    private const string InUseReason = "A tournament uses this pattern.";

    private readonly BunitContext _ctx = new();
    private readonly Mock<IOilPatternsApi> _api = new(MockBehavior.Strict);
    private readonly BunitAuthorizationContext _authorization;
    private readonly ToastService _toasts = new();
    private readonly OilPatternWarningHandoff _handoff = new();
    private readonly ApiResponses _responses = new();

    public OilPatternRecordTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authorization = _ctx.AddAuthorization();
        _authorization.SetAuthorized("staff@example.com");
        _authorization.SetPolicies(Permissions.EditOilPatterns.PolicyName, Permissions.DeleteOilPatterns.PolicyName);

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

    private void SetupRecords(params OilPatternRecordResponse[] records)
    {
        var sequence = _api.SetupSequence(x => x.GetOilPatternRecordAsync(Id, It.IsAny<CancellationToken>()));

        foreach (var record in records)
        {
            using var response = new StubApiResponse<OilPatternRecordResponse>
            {
                IsSuccessStatusCode = true,
                StatusCode = HttpStatusCode.OK,
                Content = record
            };

            sequence = sequence.ReturnsAsync(response);
        }
    }

    private void SetupUpdate()
        => _api.Setup(x => x.UpdateOilPatternAsync(Id, It.IsAny<UpdateOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(UpdatedOilPatternResponseFactory.Create()));

    private async Task SetupStaleUpdateAsync()
    {
        var response = await _responses.ProblemAsync<UpdatedOilPatternResponse>(HttpStatusCode.Conflict, StaleReason);

        _api.Setup(x => x.UpdateOilPatternAsync(Id, It.IsAny<UpdateOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupDelete(IApiResponse response)
        => _api.Setup(x => x.DeleteOilPatternAsync(Id, It.IsAny<CancellationToken>())).ReturnsAsync(response);

    private IRenderedComponent<OilPatternRecordPage> Render()
        => _ctx.Render<OilPatternRecordPage>(p => p.Add(c => c.OilPatternId, Id));

    private static Task PressAsync(IRenderedComponent<OilPatternRecordPage> cut, string text)
        => cut.FindAll("button").First(button => button.TextContent.Trim() == text).ClickAsync();

    private static async Task ConfirmDeleteAsync(IRenderedComponent<OilPatternRecordPage> cut)
    {
        await PressAsync(cut, "Delete pattern");
        await cut.FindAll("button").Last(button => button.TextContent.Trim() == "Delete pattern").ClickAsync();
    }

    [Fact(DisplayName = "The pattern, its uses and held warnings should show")]
    public void Render_ShouldShowPatternUsesAndWarnings()
    {
        // Arrange
        _handoff.Hold(Id, [OilPatternKegelWarningResponseFactory.Create()]);
        SetupRecords(OilPatternRecordResponseFactory.Create(name: "Typhoon", tournaments: [OilPatternTournamentResponseFactory.Create()]));

        // Act
        var cut = Render();

        // Assert
        cut.Find("#pattern-name").GetAttribute("value").ShouldBe("Typhoon");
        cut.Find(".uses a").TextContent.ShouldBe(OilPatternTournamentResponseFactory.ValidName);
        cut.Find(".mgmt-note-warn").TextContent.ShouldContain(OilPatternKegelWarningResponseFactory.ValidKegelName);
    }

    [Fact(DisplayName = "Someone who may only view should see facts and no buttons")]
    public void Render_ShouldShowFactsOnly_WithViewPermission()
    {
        // Arrange
        _authorization.SetPolicies();
        SetupRecords(OilPatternRecordResponseFactory.Create());

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".mgmt-facts").Count.ShouldBe(1);
        cut.FindAll("form").ShouldBeEmpty();
        cut.FindAll("button").Select(button => button.TextContent.Trim())
            .ShouldNotContain("Delete pattern");
    }

    [Fact(DisplayName = "Save should send the loaded version and every field, then say it saved")]
    public async Task Save_ShouldSendLoadedVersionAndFields()
    {
        // Arrange
        var kegelId = Guid.NewGuid();
        var record = OilPatternRecordResponseFactory.Create(
            name: "Typhoon", length: 41, volume: 24.5m, leftRatio: 2.5m, rightRatio: 3.5m, kegelId: kegelId, version: 42);
        SetupRecords(record, record);
        UpdateOilPatternRequest? sent = null;
        _api.Setup(x => x.UpdateOilPatternAsync(Id, It.IsAny<UpdateOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, UpdateOilPatternRequest, CancellationToken>((_, request, _) => sent = request)
            .ReturnsAsync(_responses.Ok(UpdatedOilPatternResponseFactory.Create([OilPatternKegelWarningResponseFactory.Create()])));
        var cut = Render();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        sent!.Version.ShouldBe(42u);
        sent.OilPattern.ShouldBe(new OilPatternInput
        {
            Name = "Typhoon",
            Length = 41,
            Volume = 24.5m,
            LeftRatio = 2.5m,
            RightRatio = 3.5m,
            KegelId = kegelId
        });
        _toasts.Current!.Title.ShouldBe("Pattern Saved");
        cut.Find(".mgmt-note-warn").TextContent.ShouldContain(OilPatternKegelWarningResponseFactory.ValidKegelName);
        cut.Find("#pattern-name").GetAttribute("value").ShouldBe("Typhoon");
    }

    [Fact(DisplayName = "Typing should tell the leave guard")]
    public async Task Change_ShouldMarkPageDirty()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create());
        var cut = Render();

        // Act
        await cut.Find("#pattern-name").ChangeAsync("My Name");

        // Assert
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    [Fact(DisplayName = "A stale save should keep the input and offer Reload")]
    public async Task Save_ShouldKeepInput_WhenStale()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create(version: 1), OilPatternRecordResponseFactory.Create(version: 2));
        await SetupStaleUpdateAsync();
        var cut = Render();
        await cut.Find("#pattern-name").ChangeAsync("My Name");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("#pattern-name").GetAttribute("value").ShouldBe("My Name");
        cut.Find(".mgmt-note-bad").TextContent.ShouldContain("Someone else may have changed this pattern.");
        cut.FindAll("button").Select(button => button.TextContent.Trim()).ShouldContain("Reload");
    }

    [Fact(DisplayName = "Delete should be blocked while the pattern is in use")]
    public async Task Delete_ShouldBeBlocked_WhenInUse()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create(tournaments: [OilPatternTournamentResponseFactory.Create()]));
        var cut = Render();

        // Act
        await PressAsync(cut, "Delete pattern");

        // Assert
        cut.Find(".blockable-reason").TextContent.ShouldBe("Used by 1 tournament");
        cut.FindAll("button").Count(button => button.TextContent.Trim() == "Delete pattern").ShouldBe(1);
    }

    [Fact(DisplayName = "A confirmed delete should return to the list")]
    public async Task Delete_ShouldReturnToList()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create());
        SetupDelete(_responses.Accepted());
        var cut = Render();

        // Act
        await ConfirmDeleteAsync(cut);

        // Assert
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/management/oil-patterns");
    }

    [Fact(DisplayName = "A delete refused as in use should refresh the uses and keep the version")]
    public async Task Delete_ShouldRefreshUses_WhenRefusedAsInUse()
    {
        // Arrange
        SetupRecords(
            OilPatternRecordResponseFactory.Create(version: 1),
            OilPatternRecordResponseFactory.Create(version: 2, tournaments: [OilPatternTournamentResponseFactory.Create()]));
        SetupDelete(await _responses.ProblemWriteAsync(HttpStatusCode.Conflict, InUseReason));
        await SetupStaleUpdateAsync();
        var cut = Render();

        // Act
        await ConfirmDeleteAsync(cut);
        var refusal = cut.Find(".mgmt-note-bad").TextContent;
        await cut.Find("form").SubmitAsync();

        // Assert
        refusal.ShouldContain(InUseReason);
        cut.Find(".uses a").TextContent.ShouldBe(OilPatternTournamentResponseFactory.ValidName);
        _api.Verify(x => x.UpdateOilPatternAsync(
            Id, It.Is<UpdateOilPatternRequest>(request => request.Version == 1), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A missing pattern should say not found")]
    public void Render_ShouldSayNotFound_WhenPatternIsMissing()
    {
        // Arrange
        using var response = new StubApiResponse<OilPatternRecordResponse> { IsSuccessStatusCode = false, StatusCode = HttpStatusCode.NotFound };
        _api.Setup(x => x.GetOilPatternRecordAsync(Id, It.IsAny<CancellationToken>())).ReturnsAsync(response);

        // Act
        var cut = Render();

        // Assert
        cut.Find("p[role=status]").TextContent.ShouldBe("Oil pattern not found.");
    }

    private async Task SetupUpdateProblemAsync(HttpStatusCode status, string reason)
        => SetupUpdateResponse(await _responses.ProblemAsync<UpdatedOilPatternResponse>(status, reason));

    private void SetupUpdateResponse(IApiResponse<UpdatedOilPatternResponse> response)
        => _api.Setup(x => x.UpdateOilPatternAsync(Id, It.IsAny<UpdateOilPatternRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

    private static IEnumerable<string> Buttons(IRenderedComponent<OilPatternRecordPage> cut)
        => cut.FindAll("button").Select(button => button.TextContent.Trim());

    [Fact(DisplayName = "A taken Kegel ID should show the reason and offer no Reload")]
    public async Task Save_ShouldNotOfferReload_WhenKegelIdIsTaken()
    {
        // Arrange
        var record = OilPatternRecordResponseFactory.Create();
        SetupRecords(record, record);
        await SetupUpdateProblemAsync(HttpStatusCode.Conflict, TakenReason);
        var cut = Render();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find(".mgmt-note-bad").TextContent.ShouldContain(TakenReason);
        Buttons(cut).ShouldNotContain("Reload");
    }

    [Fact(DisplayName = "A refused value should show the reason and offer no Reload")]
    public async Task Save_ShouldShowReason_WhenValueIsRefused()
    {
        // Arrange
        const string reason = "Kegel has no pattern with this ID.";
        SetupRecords(OilPatternRecordResponseFactory.Create());
        await SetupUpdateProblemAsync(HttpStatusCode.UnprocessableEntity, reason);
        var cut = Render();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find(".mgmt-note-bad").TextContent.ShouldContain(reason);
        Buttons(cut).ShouldNotContain("Reload");
    }

    [Fact(DisplayName = "An unknown save outcome should offer Reload")]
    public async Task Save_ShouldOfferReload_WhenOutcomeIsUnknown()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create());
        SetupUpdateResponse(_responses.Failed<UpdatedOilPatternResponse>(HttpStatusCode.InternalServerError));
        var cut = Render();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find(".mgmt-note-bad").TextContent.ShouldContain("may or may not have gone through");
        Buttons(cut).ShouldContain("Reload");
    }

    [Fact(DisplayName = "Saving a pattern that is gone should say not found")]
    public async Task Save_ShouldSayNotFound_WhenPatternIsGone()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create());
        SetupUpdateResponse(_responses.Failed<UpdatedOilPatternResponse>(HttpStatusCode.NotFound));
        var cut = Render();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("p[role=status]").TextContent.ShouldBe("Oil pattern not found.");
    }

    [Fact(DisplayName = "An unknown delete outcome should say it may have happened")]
    public async Task Delete_ShouldSayOutcomeIsUnknown_WhenItFails()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create());
        SetupDelete(_responses.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = Render();

        // Act
        await ConfirmDeleteAsync(cut);

        // Assert
        cut.Find(".mgmt-note-bad").TextContent.ShouldContain("may or may not have been deleted");
        cut.Find(".mgmt-note-bad").TextContent.ShouldNotContain("Reloading replaces what you typed");
        Buttons(cut).ShouldContain("Reload");
    }

    [Fact(DisplayName = "An unknown delete outcome should warn that Reload replaces unsaved edits")]
    public async Task Delete_ShouldWarnAboutEdits_WhenOutcomeIsUnknownAndFormIsDirty()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create());
        SetupDelete(_responses.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = Render();
        await cut.Find("#pattern-name").ChangeAsync("My Name");

        // Act
        await ConfirmDeleteAsync(cut);

        // Assert
        cut.Find(".mgmt-note-bad").TextContent.ShouldContain("Reloading replaces what you typed");
    }

    [Fact(DisplayName = "An address that is not a pattern ID should say not found")]
    public async Task Render_ShouldSayNotFound_WhenIdIsRefused()
    {
        // Arrange
        var response = await _responses.ProblemAsync<OilPatternRecordResponse>(
            HttpStatusCode.BadRequest, "Oil pattern ID must be a 26-character ULID.");
        _api.Setup(x => x.GetOilPatternRecordAsync(Id, It.IsAny<CancellationToken>())).ReturnsAsync(response);

        // Act
        var cut = Render();

        // Assert
        cut.Find("p[role=status]").TextContent.ShouldBe("Oil pattern not found.");
    }

    [Fact(DisplayName = "A distance with a fraction should name the field and say what is wrong")]
    public async Task Change_ShouldExplain_WhenDistanceIsNotWhole()
    {
        // Arrange
        SetupRecords(OilPatternRecordResponseFactory.Create());
        var cut = Render();

        // Act
        await cut.Find("#pattern-length").ChangeAsync("40.5");

        // Assert
        cut.Find(".validation-message").TextContent.ShouldBe("Distance must be a whole number.");
    }

    [Fact(DisplayName = "A failed load should offer another try")]
    public async Task Render_ShouldLoadAgain_WhenTryAgainIsClicked()
    {
        // Arrange
        var failed = _responses.Failed<OilPatternRecordResponse>(HttpStatusCode.InternalServerError);
        var loaded = _responses.Ok(OilPatternRecordResponseFactory.Create(name: "Typhoon"));
        _api.SetupSequence(x => x.GetOilPatternRecordAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(failed)
            .ReturnsAsync(loaded);
        var cut = Render();

        // Act
        await PressAsync(cut, "Try again");

        // Assert
        cut.Find("#pattern-name").GetAttribute("value").ShouldBe("Typhoon");
    }

    [Fact(DisplayName = "A viewer should see None for a missing Kegel ID and the dates of a two-day tournament")]
    public void Render_ShouldShowNoneAndDateRange_WithViewPermission()
    {
        // Arrange
        _authorization.SetPolicies();
        SetupRecords(OilPatternRecordResponseFactory.Create(tournaments:
        [
            OilPatternTournamentResponseFactory.Create(
                season: "2026 Season", startDate: new DateOnly(2026, 3, 14), endDate: new DateOnly(2026, 3, 15))
        ]));

        // Act
        var cut = Render();

        // Assert
        cut.Find(".mgmt-facts dd").TextContent.ShouldBe("None");
        cut.Find(".uses div").TextContent.ShouldBe("2026 Season, Mar 14 to Mar 15, 2026");
    }
}