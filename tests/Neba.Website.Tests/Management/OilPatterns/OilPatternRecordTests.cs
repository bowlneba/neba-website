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
    private const string StaleReason = "This pattern was changed by someone else.";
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
            .ReturnsAsync(_responses.Ok(new UpdatedOilPatternResponse { Warnings = [] }));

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

    [Fact(DisplayName = "Save should send the loaded version")]
    public async Task Save_ShouldSendLoadedVersion()
    {
        // Arrange
        var record = OilPatternRecordResponseFactory.Create(version: 42);
        SetupRecords(record, record);
        SetupUpdate();
        var cut = Render();

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        _api.Verify(x => x.UpdateOilPatternAsync(
            Id, It.Is<UpdateOilPatternRequest>(request => request.Version == 42), It.IsAny<CancellationToken>()), Times.Once);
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
        SetupRecords(OilPatternRecordResponseFactory.Create());
        await SetupStaleUpdateAsync();
        var cut = Render();
        await cut.Find("#pattern-name").ChangeAsync("My Name");

        // Act
        await cut.Find("form").SubmitAsync();

        // Assert
        cut.Find("#pattern-name").GetAttribute("value").ShouldBe("My Name");
        cut.Find(".mgmt-note-bad").TextContent.ShouldContain(StaleReason);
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
}
