using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.GetUser;
using Neba.Api.Contracts.Security.ListRoles;
using Neba.Api.Contracts.Security.UpdateUser;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Tests.TestSupport;

using Refit;
using Refit.Testing;

using EditUserPage = Neba.Website.Server.Management.Users.EditUser;

namespace Neba.Website.Tests.Management.Users;

[UnitTest]
[Component("Website.Management.Users.EditUser")]
public sealed class EditUserTests : IDisposable
{
    private const string CallerUserId = "01JX0000000000000000000001";
    private const string TargetUserId = "01JX0000000000000000000500";

    private readonly BunitContext _ctx;
    private readonly Mock<ISecurityApi> _mockApi;
    private readonly BunitAuthorizationContext _authContext;
    private readonly ToastService _toastService;
    private readonly ApiResponses _responses = new();

    public EditUserTests()
    {
        _mockApi = new Mock<ISecurityApi>(MockBehavior.Strict);

        var mockStopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        mockStopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        mockStopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authContext = _ctx.AddAuthorization();
        _authContext.SetAuthorized("test-user");
        _authContext.SetClaims(
            new Claim(ClaimTypes.NameIdentifier, CallerUserId),
            new Claim(Permissions.ClaimType, Permissions.EditUser.Value),
            new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value),
            new Claim(Permissions.ClaimType, Permissions.DeleteTournament.Value));
        _authContext.SetPolicies(Permissions.EditUser.PolicyName);

        _toastService = new ToastService();

        _ctx.Services.AddSingleton(_mockApi.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(mockStopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
        _responses.Dispose();
    }

    private IRenderedComponent<EditUserPage> RenderPage(string userId = TargetUserId)
        => _ctx.Render<EditUserPage>(parameters => parameters.Add(p => p.UserId, userId));

    private void SetupUser(UserDetailResponse user)
    {
        using var response = new StubApiResponse<UserDetailResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = user
        };

        _mockApi
            .Setup(api => api.GetUserAsync(user.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupUserFailure(string userId, HttpStatusCode status)
    {
        using var response = new StubApiResponse<UserDetailResponse>
        {
            IsSuccessStatusCode = false,
            StatusCode = status,
            Content = null
        };

        _mockApi
            .Setup(api => api.GetUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupRoles()
    {
        using var response = new StubApiResponse<ListRolesResponse>
        {
            IsSuccessStatusCode = true,
            StatusCode = HttpStatusCode.OK,
            Content = new ListRolesResponse
            {
                Roles =
                [
                    RoleResponseFactory.Create("Journalist", [Permissions.CreateArticle.Value, Permissions.EditArticle.Value])
                ]
            }
        };

        _mockApi
            .Setup(api => api.ListRolesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupLoaded(UserDetailResponse? user = null)
    {
        SetupUser(user ?? UserDetailResponseFactory.Create(
            userId: TargetUserId,
            email: "invited.staff@bowlneba.com",
            roles: ["Journalist"]));
        SetupRoles();
    }

    private void SetupUpdate(Action<UpdateUserRequest>? capture = null, bool succeeds = true)
    {
        using var response = new StubApiResponse<object>
        {
            IsSuccessStatusCode = succeeds,
            StatusCode = succeeds ? HttpStatusCode.NoContent : HttpStatusCode.Forbidden
        };

        _mockApi
            .Setup(api => api.UpdateUserAsync(TargetUserId, It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
            .Callback<string, UpdateUserRequest, CancellationToken>((_, request, _) => capture?.Invoke(request))
            .ReturnsAsync(response);
    }

    private static AngleSharp.Dom.IElement RowFor(IRenderedComponent<EditUserPage> cut, Permissions permission)
        => cut.FindAll("tbody tr").Single(row => row.Children.Length > 0 && row.Children[0].TextContent == permission.Name);

    // ── Authorization ────────────────────────────────────────────────────────

    [Theory(DisplayName = "Should say whether the account has two-factor sign-in on")]
    [InlineData(true, "On", TestDisplayName = "On")]
    [InlineData(false, "Off", TestDisplayName = "Off")]
    public void Render_ShouldShowTwoFactorStatus(bool enabled, string expected)
    {
        // Arrange
        SetupLoaded(UserDetailResponseFactory.Create(userId: TargetUserId, roles: ["Journalist"], twoFactorEnabled: enabled));

        // Act
        var cut = RenderPage();

        // Assert
        cut.Find(".edit-user-two-factor-state").TextContent.ShouldBe(expected);
    }

    [Theory(DisplayName = "Should say why two-factor sign-in can't be reset, and open nothing")]
    [InlineData(CallerUserId, "Journalist", true, "You can't reset your own two-factor sign-in. Use My Account in the account menu.", TestDisplayName = "Own account")]
    [InlineData(TargetUserId, "Admin", true, "Only an Admin can reset an Admin's two-factor sign-in.", TestDisplayName = "Admin, by someone who is not")]
    [InlineData(TargetUserId, "Journalist", false, "Two-factor sign-in is off.", TestDisplayName = "Off")]
    public async Task Reset_ShouldBeBlocked(string userId, string role, bool enabled, string reason)
    {
        // Arrange
        SetupLoaded(UserDetailResponseFactory.Create(userId: userId, roles: [role], twoFactorEnabled: enabled));
        var cut = RenderPage(userId);

        // Act
        await cut.InvokeAsync(() => ResetButton(cut).Click());

        // Assert
        cut.Find(".edit-user-two-factor .blockable-reason").TextContent.ShouldBe(reason);
        ResetButton(cut).GetAttribute("aria-disabled").ShouldBe("true");
        ResetPrompt(cut).IsOpen.ShouldBeFalse();
    }

    [Fact(DisplayName = "An Admin should be able to reset another Admin, though the overrides stay closed")]
    public async Task Reset_ShouldBeOffered_ForAdminByAdmin()
    {
        // Arrange
        _authContext.SetRoles("Admin");
        SetupLoaded(UserDetailResponseFactory.Create(userId: TargetUserId, roles: ["Admin"], twoFactorEnabled: true));
        var cut = RenderPage();

        // Act
        await cut.InvokeAsync(() => ResetButton(cut).Click());

        // Assert
        ResetPrompt(cut).IsOpen.ShouldBeTrue();
        cut.FindAll("input[type=radio]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Reset should ask first, and Cancel should call nothing")]
    public async Task Reset_ShouldCallNothing_OnCancel()
    {
        // Arrange
        SetupLoaded(UserDetailResponseFactory.Create(userId: TargetUserId, email: "invited.staff@bowlneba.com", roles: ["Journalist"], twoFactorEnabled: true));
        var cut = RenderPage();
        await cut.InvokeAsync(() => ResetButton(cut).Click());
        var message = ResetPrompt(cut).Message;

        // Act
        await cut.InvokeAsync(() => ResetPrompt(cut).OnCancel.InvokeAsync());

        // Assert
        message.ShouldBe("This removes invited.staff@bowlneba.com's authenticator and recovery codes, signs out their other sessions and emails them.");
        ResetPrompt(cut).IsOpen.ShouldBeFalse();
        cut.Markup.ShouldNotContain("Unable to Reset Two-Factor");
        cut.Find(".edit-user-two-factor-state").TextContent.ShouldBe("On");
    }

    [Fact(DisplayName = "A reset should show two-factor off without reloading, and keep unsaved changes")]
    public async Task Reset_ShouldChangeTheStatusInPlace()
    {
        // Arrange
        var userReads = 0;
        var user = UserDetailResponseFactory.Create(userId: TargetUserId, email: "invited.staff@bowlneba.com", roles: ["Journalist"], twoFactorEnabled: true);
        SetupRoles();
        _mockApi
            .Setup(api => api.GetUserAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((_, _) => userReads++)
            .ReturnsAsync(_responses.Ok(user));
        _mockApi
            .Setup(api => api.ResetTwoFactorAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Accepted());
        var cut = RenderPage();
        await cut.InvokeAsync(() => RowFor(cut, Permissions.DeleteTournament).QuerySelector("input[value=added]")!.Change("added"));
        await cut.InvokeAsync(() => ResetButton(cut).Click());

        // Act
        await cut.InvokeAsync(() => ResetPrompt(cut).OnConfirm.InvokeAsync());

        // Assert
        cut.Find(".edit-user-two-factor-state").TextContent.ShouldBe("Off");
        ResetPrompt(cut).IsOpen.ShouldBeFalse();
        RowFor(cut, Permissions.DeleteTournament).QuerySelector("input[value=added]")!.HasAttribute("checked").ShouldBeTrue();
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
        userReads.ShouldBe(1);
        var toast = _toastService.Current.ShouldNotBeNull();
        toast.Title.ShouldBe("Two-Factor Reset");
        toast.Severity.ShouldBe(NotifySeverity.Success);
        toast.Message.ShouldBe("Two-factor sign-in was reset. invited.staff@bowlneba.com was sent an email.");
    }

    [Fact(DisplayName = "A refusal that arrives after the page moved to another user should not be shown on them")]
    public async Task Reset_ShouldIgnoreALateRefusal_ForAnotherUser()
    {
        // Arrange
        const string OtherUserId = "01JX0000000000000000000600";
        SetupLoaded(UserDetailResponseFactory.Create(userId: TargetUserId, roles: ["Journalist"], twoFactorEnabled: true));
        SetupUser(UserDetailResponseFactory.Create(userId: OtherUserId, roles: ["Journalist"], twoFactorEnabled: true));
        var answer = new TaskCompletionSource<Refit.IApiResponse>();
        _mockApi
            .Setup(api => api.ResetTwoFactorAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .Returns(answer.Task);
        var cut = RenderPage();
        await cut.InvokeAsync(() => ResetButton(cut).Click());
        var prompt = ResetPrompt(cut);
        var pending = cut.InvokeAsync(() => prompt.OnConfirm.InvokeAsync());
        cut.Render(parameters => parameters.Add(p => p.UserId, OtherUserId));

        // Act
        await cut.InvokeAsync(() => answer.SetResult(_responses.FailedWrite(HttpStatusCode.Forbidden)));
        await pending;

        // Assert
        cut.Markup.ShouldNotContain("Unable to Reset Two-Factor");
        cut.Find(".edit-user-two-factor-state").TextContent.ShouldBe("On");
    }

    [Theory(DisplayName = "A failed reset should say so under its own title and suggest reloading")]
    [InlineData(HttpStatusCode.Conflict, "The account changed. Reload this user and try again.", TestDisplayName = "With a reason")]
    [InlineData(HttpStatusCode.Forbidden, "Two-factor sign-in was not reset. Reload this user and try again.", TestDisplayName = "Without one")]
    public async Task Reset_ShouldReportAFailure(HttpStatusCode status, string expected)
    {
        // Arrange
        SetupLoaded(UserDetailResponseFactory.Create(userId: TargetUserId, roles: ["Journalist"], twoFactorEnabled: true));
        var answer = status == HttpStatusCode.Conflict
            ? await _responses.ProblemWriteAsync(status, "The account changed.")
            : _responses.FailedWrite(status);
        _mockApi
            .Setup(api => api.ResetTwoFactorAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);
        var cut = RenderPage();
        await cut.InvokeAsync(() => ResetButton(cut).Click());

        // Act
        await cut.InvokeAsync(() => ResetPrompt(cut).OnConfirm.InvokeAsync());

        // Assert
        cut.Markup.ShouldContain("Unable to Reset Two-Factor");
        cut.Markup.ShouldContain(expected);
        cut.Find(".edit-user-two-factor-state").TextContent.ShouldBe("On");
    }

    [Theory(DisplayName = "A reset with a lost answer should show what the account says now")]
    [InlineData(false, "Off", null, TestDisplayName = "It went through")]
    [InlineData(true, "On", "Two-factor sign-in was not reset. Reload this user and try again.", TestDisplayName = "It did not")]
    public async Task Reset_ShouldReadTheUser_WhenTheOutcomeIsUnknown(bool isStillOn, string state, string? error)
    {
        // Arrange
        SetupRoles();
        _mockApi
            .SetupSequence(api => api.GetUserAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(UserDetailResponseFactory.Create(userId: TargetUserId, roles: ["Journalist"], twoFactorEnabled: true)))
            .ReturnsAsync(_responses.Ok(UserDetailResponseFactory.Create(userId: TargetUserId, roles: ["Journalist"], twoFactorEnabled: isStillOn)));
        _mockApi
            .Setup(api => api.ResetTwoFactorAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.FailedWrite(HttpStatusCode.InternalServerError));
        var cut = RenderPage();
        await cut.InvokeAsync(() => RowFor(cut, Permissions.DeleteTournament).QuerySelector("input[value=added]")!.Change("added"));
        await cut.InvokeAsync(() => ResetButton(cut).Click());

        // Act
        await cut.InvokeAsync(() => ResetPrompt(cut).OnConfirm.InvokeAsync());

        // Assert
        cut.Find(".edit-user-two-factor-state").TextContent.ShouldBe(state);
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
        if (error is null)
        {
            _toastService.Current.ShouldNotBeNull().Message.ShouldBe("Two-factor sign-in was reset.");
            cut.Markup.ShouldNotContain("Unable to Reset Two-Factor");
        }
        else
        {
            cut.Markup.ShouldContain(error);
        }
    }

    [Fact(DisplayName = "A reset whose outcome can't be read should say it is unknown")]
    public async Task Reset_ShouldSayTheOutcomeIsUnknown_WhenTheUserCannotBeRead()
    {
        // Arrange
        SetupRoles();
        _mockApi
            .SetupSequence(api => api.GetUserAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_responses.Ok(UserDetailResponseFactory.Create(userId: TargetUserId, roles: ["Journalist"], twoFactorEnabled: true)))
            .ThrowsAsync(new HttpRequestException("connection lost"));
        _mockApi
            .Setup(api => api.ResetTwoFactorAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("connection lost"));
        var cut = RenderPage();
        await cut.InvokeAsync(() => ResetButton(cut).Click());

        // Act
        await cut.InvokeAsync(() => ResetPrompt(cut).OnConfirm.InvokeAsync());

        // Assert
        cut.Markup.ShouldContain("We couldn't confirm whether two-factor sign-in was reset. Reload this user to check.");
        cut.Markup.ShouldNotContain("Two-factor sign-in was not reset.");
    }

    private static AngleSharp.Dom.IElement ResetButton(IRenderedComponent<EditUserPage> cut)
        => cut.Find(".edit-user-two-factor button");

    private static ConfirmActionModal ResetPrompt(IRenderedComponent<EditUserPage> cut)
        => cut.FindComponents<ConfirmActionModal>().Single(modal => modal.Instance.Title == "Reset two-factor sign-in?").Instance;

    [Fact(DisplayName = "Should show a permission message when the caller lacks EditUser")]
    public void Render_ShouldShowPermissionMessage_WhenCallerLacksEditUser()
    {
        // Arrange
        _authContext.SetPolicies();

        // Act
        var cut = RenderPage();

        // Assert
        cut.Markup.ShouldContain("You don't have permission to edit users.");
        cut.Find("a.neba-btn-secondary").GetAttribute("href").ShouldBe("/management/users");
    }

    // A strict mock's exception would be swallowed by ApiExecutor's catch-all, so the
    // explicit Times.Never verify is the only thing that proves the guard in OnParametersSetAsync.
    [Fact(DisplayName = "Should not call the API when the caller lacks EditUser")]
    public void Render_ShouldNotCallApi_WhenCallerLacksEditUser()
    {
        // Arrange
        _authContext.SetPolicies();

        // Act
        RenderPage();

        // Assert
        _mockApi.Verify(api => api.GetUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockApi.Verify(api => api.ListRolesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Should show a loading skeleton while the user is loading")]
    public void Render_ShouldShowSkeleton_WhileLoading()
    {
        // Arrange
        _mockApi
            .Setup(api => api.GetUserAsync(TargetUserId, It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource<IApiResponse<UserDetailResponse>>().Task);
        _mockApi
            .Setup(api => api.ListRolesAsync(It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource<IApiResponse<ListRolesResponse>>().Task);

        // Act
        var cut = RenderPage();

        // Assert
        cut.Markup.ShouldContain("aria-busy=\"true\"");
    }

    [Fact(DisplayName = "Should show a not found message when the user does not exist")]
    public void Render_ShouldShowNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        SetupUserFailure(TargetUserId, HttpStatusCode.NotFound);
        SetupRoles();

        // Act
        var cut = RenderPage();

        // Assert
        cut.Markup.ShouldContain("This user could not be found.");
        cut.Find("a.neba-btn-secondary").GetAttribute("href").ShouldBe("/management/users");
    }

    [Fact(DisplayName = "Should show an error alert when the user fails to load")]
    public void Render_ShouldShowLoadError_WhenUserFailsToLoad()
    {
        // Arrange
        SetupUserFailure(TargetUserId, HttpStatusCode.InternalServerError);
        SetupRoles();

        // Act
        var cut = RenderPage();

        // Assert
        cut.Markup.ShouldContain("Unable to Load User");
    }

    // ── Special accounts ─────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show the Admin note and no switches or Save for an Admin user")]
    public void Render_ShouldShowAdminNote_ForAdminUser()
    {
        // Arrange
        SetupLoaded(UserDetailResponseFactory.Create(userId: TargetUserId, roles: ["Admin"]));

        // Act
        var cut = RenderPage();

        // Assert
        cut.Markup.ShouldContain("Admins have every permission");
        cut.FindAll("input[type=radio]").ShouldBeEmpty();
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Contains("Save changes"));
    }

    [Fact(DisplayName = "Should show the section read-only with no Save on the caller's own account")]
    public void Render_ShouldBeReadOnly_ForOwnAccount()
    {
        // Arrange
        SetupUser(UserDetailResponseFactory.Create(userId: CallerUserId, roles: ["Journalist"]));
        SetupRoles();

        // Act
        var cut = RenderPage(CallerUserId);

        // Assert
        cut.Markup.ShouldContain("You can't change your own permissions");
        cut.FindAll("input[type=radio]").ShouldAllBe(radio => radio.HasAttribute("disabled"));
        cut.FindAll("button").ShouldNotContain(button => button.TextContent.Contains("Save changes"));
    }

    // ── Editing ──────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should seed the switches from the loaded added and removed sets")]
    public void Render_ShouldSeedSwitches_FromLoadedSets()
    {
        // Arrange
        SetupLoaded(UserDetailResponseFactory.Create(
            userId: TargetUserId,
            roles: ["Journalist"],
            addedPermissions: [Permissions.CreateSponsor.Value],
            removedPermissions: [Permissions.CreateArticle.Value]));

        // Act
        var cut = RenderPage();

        // Assert
        RowFor(cut, Permissions.CreateSponsor).QuerySelector("input[value=added]")!.HasAttribute("checked").ShouldBeTrue();
        RowFor(cut, Permissions.CreateArticle).QuerySelector("input[value=removed]")!.HasAttribute("checked").ShouldBeTrue();
        RowFor(cut, Permissions.EditArticle).QuerySelector("input[value=default]")!.HasAttribute("checked").ShouldBeTrue();
    }

    [Fact(DisplayName = "Should mark the form dirty when a switch changes")]
    public async Task Change_ShouldMarkFormDirty()
    {
        // Arrange
        SetupLoaded();
        var cut = RenderPage();

        // Act
        await cut.InvokeAsync(() => RowFor(cut, Permissions.DeleteTournament).QuerySelector("input[value=added]")!.Change("added"));

        // Assert
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should send the exact sorted added and removed sets when saving")]
    public async Task Save_ShouldSendSortedSets()
    {
        // Arrange
        UpdateUserRequest? sent = null;
        SetupLoaded();
        SetupUpdate(request => sent = request);
        var cut = RenderPage();

        await cut.InvokeAsync(() => RowFor(cut, Permissions.DeleteTournament).QuerySelector("input[value=added]")!.Change("added"));
        await cut.InvokeAsync(() => RowFor(cut, Permissions.CreateArticle).QuerySelector("input[value=added]")!.Change("added"));
        await cut.InvokeAsync(() => RowFor(cut, Permissions.EditArticle).QuerySelector("input[value=removed]")!.Change("removed"));

        // Act
        await cut.InvokeAsync(() => cut.Find("button.neba-btn-primary").Click());

        // Assert
        sent.ShouldNotBeNull();
        sent.UserId.ShouldBe(TargetUserId);
        sent.User.Version.ShouldBe(UserDetailResponseFactory.ValidVersion);
        sent.User.AddedPermissions.ShouldBe([Permissions.CreateArticle.Value, Permissions.DeleteTournament.Value]);
        sent.User.RemovedPermissions.ShouldBe([Permissions.EditArticle.Value]);
    }

    [Fact(DisplayName = "Should toast, clear dirty and navigate to the Users list when saving succeeds")]
    public async Task Save_ShouldToastAndNavigate_WhenSaveSucceeds()
    {
        // Arrange
        SetupLoaded();
        SetupUpdate();
        var cut = RenderPage();
        await cut.InvokeAsync(() => RowFor(cut, Permissions.DeleteTournament).QuerySelector("input[value=added]")!.Change("added"));

        // Act
        await cut.InvokeAsync(() => cut.Find("button.neba-btn-primary").Click());

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Success);
        _toastService.Current.Message.ShouldContain("invited.staff@bowlneba.com");
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
        await cut.WaitForAssertionAsync(() =>
            _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/management/users"));
    }

    [Fact(DisplayName = "Should show an error alert and keep the form when saving fails")]
    public async Task Save_ShouldShowErrorAndKeepForm_WhenSaveFails()
    {
        // Arrange
        SetupLoaded();
        SetupUpdate(succeeds: false);
        var cut = RenderPage();
        await cut.InvokeAsync(() => RowFor(cut, Permissions.DeleteTournament).QuerySelector("input[value=added]")!.Change("added"));

        // Act
        await cut.InvokeAsync(() => cut.Find("button.neba-btn-primary").Click());

        // Assert
        cut.Markup.ShouldContain("Unable to Save User");
        RowFor(cut, Permissions.DeleteTournament).QuerySelector("input[value=added]")!.HasAttribute("checked").ShouldBeTrue();
    }

    [Fact(DisplayName = "Should link back to the users list, name the user and offer the edit-user help")]
    public void Render_ShouldShowHeader_WhenLoaded()
    {
        // Arrange
        SetupLoaded();

        // Act
        var cut = RenderPage();

        // Assert
        cut.Find("a.neba-link").GetAttribute("href").ShouldBe("/management/users");
        cut.Markup.ShouldContain("Change the permissions for invited.staff@bowlneba.com.");
        cut.FindComponent<HelpButton>().Instance.DocName.ShouldBe("edit-user");
    }

    [Fact(DisplayName = "Cancel should go back to the users list")]
    public async Task Cancel_ShouldReturnToList()
    {
        // Arrange
        SetupLoaded();
        var cut = RenderPage();

        // Act
        await cut.InvokeAsync(() => cut.FindAll("button").Single(button => button.TextContent.Trim() == "Cancel").Click());

        // Assert
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/management/users");
    }

    [Fact(DisplayName = "A save refused as out of date should offer a reload, which takes the account as it is now")]
    public async Task Save_ShouldOfferReload_WhenAccountChanged()
    {
        // Arrange
        SetupLoaded();
        using var request = new HttpRequestMessage(HttpMethod.Put, "https://api.test/security/users");
        using var refused = new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = new StringContent("""{"detail":"Someone else changed this account."}""")
        };
        using var conflict = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = HttpStatusCode.Conflict,
            Error = await ApiException.Create(request, HttpMethod.Put, refused, new RefitSettings())
        };
        _mockApi
            .Setup(api => api.UpdateUserAsync(TargetUserId, It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(conflict);
        var cut = RenderPage();
        await cut.InvokeAsync(() => cut.Find("button.neba-btn-primary").Click());
        cut.Markup.ShouldContain("Someone else changed this account.");

        // Act
        await cut.InvokeAsync(() => cut.Find("button.edit-user-reload").Click());

        // Assert
        cut.FindAll("button.edit-user-reload").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Unable to Save User");
        _mockApi.Verify(api => api.GetUserAsync(TargetUserId, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "A reload that fails should show the load error in place of the old form")]
    public async Task Reload_ShouldShowLoadError_WhenUserFailsToLoad()
    {
        // Arrange
        SetupLoaded();
        using var request = new HttpRequestMessage(HttpMethod.Put, "https://api.test/security/users");
        using var refused = new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = new StringContent("""{"detail":"Someone else changed this account."}""")
        };
        using var conflict = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = HttpStatusCode.Conflict,
            Error = await ApiException.Create(request, HttpMethod.Put, refused, new RefitSettings())
        };
        _mockApi
            .Setup(api => api.UpdateUserAsync(TargetUserId, It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(conflict);
        var cut = RenderPage();
        await cut.InvokeAsync(() => cut.Find("button.neba-btn-primary").Click());
        SetupUserFailure(TargetUserId, HttpStatusCode.InternalServerError);

        // Act
        await cut.InvokeAsync(() => cut.Find("button.edit-user-reload").Click());

        // Assert
        cut.Markup.ShouldContain("Unable to Load User");
        cut.FindAll("button.neba-btn-primary").ShouldBeEmpty();
    }
}