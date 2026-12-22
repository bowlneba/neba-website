using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments.Portal;

using Refit.Testing;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentDangerZone")]
public sealed class TournamentDangerZoneTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();
    private readonly Mock<ITournamentsApi> _api = new(MockBehavior.Strict);
    private readonly ToastService _toastService = new();
    private readonly BunitAuthorizationContext _auth;
    private int _statusChanges;

    public TournamentDangerZoneTests()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(provider => provider.GetTimestamp()).Returns(0L);
        stopwatch.Setup(provider => provider.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _auth.SetAuthorized("staff@example.com");

        _ctx.Services.AddSingleton(_api.Object);
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton<HelpDocumentService>();
        _ctx.Services.AddSingleton(sp =>
            new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    private IRenderedComponent<TournamentDangerZone> Render(string status = "Scheduled", params Permissions[] permissions)
    {
        _auth.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);

        return _ctx.Render<TournamentDangerZone>(parameters => parameters
            .Add(zone => zone.TournamentId, Id)
            .Add(zone => zone.Name, "Winter Singles")
            .Add(zone => zone.Status, status)
            .Add(zone => zone.OnStatusChanged, () => _statusChanges++));
    }

    private static StubApiResponse<object> Answer(HttpStatusCode status)
        => new() { IsSuccessStatusCode = status == HttpStatusCode.NoContent, StatusCode = status };

    [Theory(DisplayName = "Should show each action only to its permission, and truncate and cancel only while Scheduled")]
    [InlineData("Scheduled", true, false, true, false, TestDisplayName = "Status permission, scheduled")]
    [InlineData("Scheduled", false, true, false, true, TestDisplayName = "Delete permission, scheduled")]
    [InlineData("Scheduled", true, true, true, true, TestDisplayName = "Both permissions")]
    [InlineData("Completed", true, true, false, true, TestDisplayName = "Completed")]
    [InlineData("Truncated", true, false, false, false, TestDisplayName = "Truncated, nothing to do")]
    [InlineData("Cancelled", true, false, false, false, TestDisplayName = "Cancelled, nothing to do")]
    [InlineData("Scheduled", false, false, false, false, TestDisplayName = "No permission")]
    public void Render_ShouldShowActions_WhenPermittedAndStatusAllows(
        string status, bool canManage, bool canDelete, bool showsStatusActions, bool showsDelete)
    {
        // Arrange
        Permissions[] permissions =
        [
            .. canManage ? new[] { Permissions.ManageTournamentStatus } : [],
            .. canDelete ? new[] { Permissions.DeleteTournament } : [],
        ];

        // Act
        var cut = Render(status, permissions);

        // Assert
        cut.FindAll(".danger-zone-truncate").Count.ShouldBe(showsStatusActions ? 1 : 0);
        cut.FindAll(".danger-zone-cancel").Count.ShouldBe(showsStatusActions ? 1 : 0);
        cut.FindAll(".danger-zone-delete").Count.ShouldBe(showsDelete ? 1 : 0);
        cut.FindAll(".danger-zone").Count.ShouldBe(showsStatusActions || showsDelete ? 1 : 0);
    }

    [Theory(DisplayName = "Should ask first, and do nothing when the person backs out")]
    [InlineData(".danger-zone-truncate", "Mark tournament truncated?", TestDisplayName = "Truncate")]
    [InlineData(".danger-zone-cancel", "Cancel this tournament?", TestDisplayName = "Cancel")]
    [InlineData(".danger-zone-delete", "Delete tournament?", TestDisplayName = "Delete")]
    public void Click_ShouldAskFirst_WhenActionIsChosen(string button, string question)
    {
        // Arrange
        var cut = Render("Scheduled", Permissions.ManageTournamentStatus, Permissions.DeleteTournament);

        // Act
        cut.Find(button).Click();
        var asked = cut.Markup.Contains(question, StringComparison.Ordinal);
        cut.Find("button.confirm-action-modal-cancel").Click();

        // Assert. ApiExecutor catches what the strict mock throws, so ask the mock itself.
        _api.VerifyNoOtherCalls();
        asked.ShouldBeTrue();
        cut.Markup.ShouldNotContain(question);
        _statusChanges.ShouldBe(0);
    }

    [Theory(DisplayName = "Should say how truncating went, and ask the page to load again only when it worked")]
    [InlineData(HttpStatusCode.NoContent, "Tournament Truncated", NotifySeverity.Success, 1, TestDisplayName = "Succeeds")]
    [InlineData(HttpStatusCode.Conflict, "Truncate Failed", NotifySeverity.Error, 0, TestDisplayName = "Fails")]
    public void Truncate_ShouldReportResult_WhenConfirmed(
        HttpStatusCode answer, string title, NotifySeverity severity, int changes)
    {
        // Arrange
        using var response = Answer(answer);
        _api.Setup(api => api.TruncateTournamentAsync(Id, It.IsAny<CancellationToken>())).ReturnsAsync(response);
        var cut = Render(permissions: Permissions.ManageTournamentStatus);
        cut.Find(".danger-zone-truncate").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        var toast = _toastService.Current.ShouldNotBeNull();
        toast.Title.ShouldBe(title);
        toast.Severity.ShouldBe(severity);
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
        _statusChanges.ShouldBe(changes);
    }

    [Theory(DisplayName = "Should say how cancelling went, and ask the page to load again only when it worked")]
    [InlineData(HttpStatusCode.NoContent, "Tournament Cancelled", NotifySeverity.Success, 1, TestDisplayName = "Succeeds")]
    [InlineData(HttpStatusCode.Conflict, "Cancel Failed", NotifySeverity.Error, 0, TestDisplayName = "Fails")]
    public void Cancel_ShouldReportResult_WhenConfirmed(
        HttpStatusCode answer, string title, NotifySeverity severity, int changes)
    {
        // Arrange
        using var response = Answer(answer);
        _api.Setup(api => api.CancelTournamentAsync(Id, It.IsAny<CancellationToken>())).ReturnsAsync(response);
        var cut = Render(permissions: Permissions.ManageTournamentStatus);
        cut.Find(".danger-zone-cancel").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        var toast = _toastService.Current.ShouldNotBeNull();
        toast.Title.ShouldBe(title);
        toast.Severity.ShouldBe(severity);
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
        _statusChanges.ShouldBe(changes);
    }

    [Theory(DisplayName = "Should leave for the schedule after a delete, and stay when it fails")]
    [InlineData(HttpStatusCode.NoContent, "Tournament Deleted", NotifySeverity.Success, true, TestDisplayName = "Succeeds")]
    [InlineData(HttpStatusCode.Conflict, "Delete Failed", NotifySeverity.Error, false, TestDisplayName = "Fails")]
    public void Delete_ShouldLeaveOnlyOnSuccess_WhenConfirmed(
        HttpStatusCode answer, string title, NotifySeverity severity, bool leaves)
    {
        // Arrange
        using var response = Answer(answer);
        _api.Setup(api => api.DeleteTournamentAsync(Id, It.IsAny<CancellationToken>())).ReturnsAsync(response);
        var cut = Render(permissions: Permissions.DeleteTournament);
        cut.Find(".danger-zone-delete").Click();

        var dialog = cut.Markup;

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        dialog.ShouldContain("Winter Singles");
        var toast = _toastService.Current.ShouldNotBeNull();
        toast.Title.ShouldBe(title);
        toast.Severity.ShouldBe(severity);
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.EndsWith("/tournaments", StringComparison.Ordinal).ShouldBe(leaves);
    }
}