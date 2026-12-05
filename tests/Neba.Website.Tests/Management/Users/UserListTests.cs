using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.ListUsers;
using Neba.Api.Contracts.Security.ResetPassword;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Help;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

using Refit;
using Refit.Testing;

using UserListPage = Neba.Website.Server.Management.Users.UserList;

namespace Neba.Website.Tests.Management.Users;

[UnitTest]
[Component("Website.Management.Users.UserList")]
public sealed class UserListTests : IDisposable
{
    private readonly BunitContext _ctx;
    private readonly Mock<ISecurityApi> _mockApi;
    private readonly BunitAuthorizationContext _authContext;
    private readonly ToastService _toastService;

    public UserListTests()
    {
        _mockApi = new Mock<ISecurityApi>(MockBehavior.Strict);

        var mockStopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        mockStopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        mockStopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _authContext = _ctx.AddAuthorization();
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName);

        _toastService = new ToastService();

        _ctx.Services.AddSingleton(_mockApi.Object);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(mockStopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton<HelpDocumentService>();

        // The page loads only while the address is its own.
        Navigate("/management/users");
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    // ── Authorization ────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show permission denied message when user lacks GetUsers permission")]
    public void Render_ShouldShowPermissionDenied_WhenUserLacksPermission()
    {
        // Arrange
        _authContext.SetPolicies();

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Markup.ShouldContain("You don't have permission to view users.");
        cut.Find("a.neba-btn-secondary").GetAttribute("href").ShouldBe("/management");
    }

    [Fact(DisplayName = "Should not call ListUsersAsync when user lacks GetUsers permission")]
    public void OnParametersSet_ShouldNotCallListUsersAsync_WhenUserLacksPermission()
    {
        // Arrange - AuthorizeView only gates rendered markup, not OnParametersSetAsync, so this
        // guards against the lifecycle method firing the API call regardless of authorization.
        _authContext.SetPolicies();

        // Act
        _ctx.Render<UserListPage>();

        // Assert
        _mockApi.Verify(x => x.ListUsersAsync(It.IsAny<string?>(), It.IsAny<bool?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── Loading state ────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show loading skeleton while API is pending")]
    public void Render_ShouldShowLoadingSkeleton_WhileLoading()
    {
        // Arrange
        _mockApi
            .Setup(x => x.ListUsersAsync(It.IsAny<string?>(), It.IsAny<bool?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource<IApiResponse<PaginationResponse<UserSummaryResponse>>>().Task);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find("[role=status]").GetAttribute("aria-label").ShouldBe("Loading users"));
    }

    // ── Error state ──────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show error alert when API call fails")]
    public void Render_ShouldShowErrorAlert_WhenApiFails()
    {
        // Arrange
        SetupFailureResponse(System.Net.HttpStatusCode.InternalServerError);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Markup.ShouldContain("Error Loading Users");
    }

    [Fact(DisplayName = "Should load the users again when Try again is chosen after a failure")]
    public async Task TryAgain_ShouldReloadUsers_WhenFirstLoadFailed()
    {
        // Arrange
        SetupFailureResponse(System.Net.HttpStatusCode.InternalServerError);
        var cut = _ctx.Render<UserListPage>();
        SetupSuccessResponse([], totalItems: 0);

        // Act
        await cut.InvokeAsync(() => cut.Find("button.users-retry").Click());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("There are no users."));
        cut.FindAll("button.users-retry").ShouldBeEmpty();
        cut.Markup.ShouldNotContain("Error Loading Users");
    }

    // ── Empty state ──────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should say there are no users when the list is empty")]
    public void Render_ShouldShowEmptyRow_WhenNoUsersExist()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Markup.ShouldContain("There are no users.");
    }

    [Fact(DisplayName = "Should say every invitation was accepted when the invited list is empty")]
    public void Render_ShouldSayAllAccepted_WhenInvitedListIsEmpty()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);
        Navigate("/management/users?status=invited");

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Markup.ShouldContain("Every invitation has been accepted.");
    }

    [Fact(DisplayName = "Should give every table header a col scope")]
    public void Render_ShouldGiveEveryTableHeaderColScope()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.FindAll("th").ShouldAllBe(th => th.GetAttribute("scope") == "col");
    }

    // ── Table rows ───────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show a row for each user with email, roles, and status")]
    public void Render_ShouldShowRow_ForEachUser()
    {
        // Arrange
        var confirmed = UserSummaryResponseFactory.Create(email: "confirmed@bowlneba.com", emailConfirmed: true, roles: ["Webmaster"]);
        var pending = UserSummaryResponseFactory.Create(email: "pending@bowlneba.com", emailConfirmed: false, roles: ["Staff"]);
        SetupSuccessResponse([confirmed, pending], totalItems: 2);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Markup.ShouldContain("confirmed@bowlneba.com");
        cut.Markup.ShouldContain("Webmaster");
        cut.Markup.ShouldContain("Active");
        cut.Markup.ShouldContain("pending@bowlneba.com");
        cut.Markup.ShouldContain("Staff");
        cut.Markup.ShouldContain("Invite Pending");
    }

    // ── Search and status ────────────────────────────────────────────────────

    [Fact(DisplayName = "Typing should ask the API for the matching users, on every page")]
    public void Input_ShouldAskApiForMatches_WhenTyping()
    {
        // Arrange
        SetupSuccessResponse([UserSummaryResponseFactory.Create()], totalItems: 1);
        var cut = RenderWithoutPause();

        // Act
        cut.Find("input.users-search").Input(" webmaster ");

        // Assert
        _mockApi.Verify(x => x.ListUsersAsync("webmaster", null, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A search that matches nothing should say so, naming the search")]
    public void Input_ShouldShowNoMatchRow_WhenNothingMatches()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);
        var cut = RenderWithoutPause();

        // Act
        cut.Find("input.users-search").Input("nomatch");

        // Assert
        cut.Find("tbody td").TextContent.ShouldBe("No users match \"nomatch\".");
    }

    [Fact(DisplayName = "A search on a later page should go back to the first page")]
    public void Input_ShouldReturnToFirstPage_WhenSearchingFromALaterPage()
    {
        // Arrange
        SetupSuccessResponse([UserSummaryResponseFactory.Create()], totalItems: 45, pageNumber: 2);
        Navigate("/management/users?status=invited&page=2");
        var cut = RenderWithoutPause();

        // Act
        cut.Find("input.users-search").Input("a");

        // Assert
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/management/users?status=invited");
    }

    [Fact(DisplayName = "The invited status in the address should ask for unconfirmed users only")]
    public void Render_ShouldAskForUnconfirmed_WhenAddressSaysInvited()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);
        Navigate("/management/users?status=invited");

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        _mockApi.Verify(x => x.ListUsersAsync(null, false, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
        cut.Find("select.users-status").GetAttribute("value").ShouldBe("invited");
    }

    [Fact(DisplayName = "Choosing the invited status should put it in the address")]
    public void Change_ShouldPutStatusInAddress_WhenInvitedChosen()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);
        Navigate("/management/users");
        var cut = _ctx.Render<UserListPage>();

        // Act
        cut.Find("select.users-status").Change("invited");

        // Assert
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/management/users?status=invited");
    }

    // ── Pagination ───────────────────────────────────────────────────────────

    [Fact(DisplayName = "Choosing a status during the typing pause should load the list only once")]
    public async Task Change_ShouldLoadOnce_WhenStatusChosenDuringTypingPause()
    {
        // Arrange
        SetupSuccessResponse([UserSummaryResponseFactory.Create()], totalItems: 1);
        var cut = _ctx.Render<UserListPage>(parameters => parameters.Add(p => p.SearchDebounceMilliseconds, 200));
        var typing = cut.Find("input.users-search").InputAsync(new ChangeEventArgs { Value = "web" });

        // Act
        await cut.Find("select.users-status").ChangeAsync(new ChangeEventArgs { Value = "invited" });
        await typing;

        // Assert
        _mockApi.Verify(x => x.ListUsersAsync("web", false, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Should call API with page 1 when no page parameter is provided")]
    public void OnInit_ShouldCallApi_WithPageOne_WhenNoPageParameter()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);

        // Act
        _ctx.Render<UserListPage>();

        // Assert
        _mockApi.Verify(
            x => x.ListUsersAsync(null, null, 1, 20, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "Should call API with specified page number")]
    public void OnInit_ShouldCallApi_WithSpecifiedPage()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0, pageNumber: 2);
        NavigateToPage(2);

        // Act
        _ctx.Render<UserListPage>();

        // Assert
        _mockApi.Verify(
            x => x.ListUsersAsync(null, null, 2, 20, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "Should link to the next page when there are multiple pages")]
    public void Render_ShouldShowPagination_WhenMultiplePagesExist()
    {
        // Arrange
        var users = UserSummaryResponseFactory.Bogus(10, 5);
        SetupSuccessResponse(users, totalItems: 45);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Find("nav[aria-label='User pages'] a").GetAttribute("href").ShouldBe("/management/users?page=2");
    }

    [Fact(DisplayName = "Should link to no other page when only one page of users exists")]
    public void Render_ShouldNotShowPagination_WhenOnlyOnePage()
    {
        // Arrange
        var users = UserSummaryResponseFactory.Bogus(3, 12);
        SetupSuccessResponse(users, totalItems: 3);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.FindAll("nav[aria-label='User pages'] a").ShouldBeEmpty();
    }

    [Fact(DisplayName = "On page 2 the pager should say where it is and link back without a page number")]
    public void Render_ShouldLinkFirstPageWithoutNumber_WhenOnPageTwo()
    {
        // Arrange
        SetupSuccessResponse(UserSummaryResponseFactory.Bogus(10, 21), totalItems: 45, pageNumber: 2);
        NavigateToPage(2);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        var pager = cut.Find("nav[aria-label='User pages']");
        pager.TextContent.ShouldContain("Page 2 of 3");
        pager.QuerySelector("a")!.GetAttribute("href").ShouldBe("/management/users");
    }

    [Fact(DisplayName = "Should lay the table out for phones, with the actions column labelled")]
    public void Render_ShouldUseThePhoneLayout_WhenUsersLoad()
    {
        // Arrange
        SetupSuccessResponse([UserSummaryResponseFactory.Create()], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Find("table").ClassList.ShouldContain("neba-data-table");
        cut.FindAll("th")[^1].TextContent.ShouldBe("Actions");
    }

    // ── Reset password: visibility ──────────────────────────────────────────

    [Fact(DisplayName = "Should not show reset password button when user lacks ResetUserPassword permission")]
    public void Render_ShouldNotShowResetButton_WhenUserLacksPermission()
    {
        // Arrange
        var user = UserSummaryResponseFactory.Create();
        SetupSuccessResponse([user], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.FindAll("button.users-reset").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show reset password button when user has ResetUserPassword permission")]
    public void Render_ShouldShowResetButton_WhenUserHasPermission()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.ResetUserPassword.PolicyName);
        var user = UserSummaryResponseFactory.Create();
        SetupSuccessResponse([user], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.FindAll("button.users-reset").Count.ShouldBe(1);
    }

    // ── Reset password: flow ────────────────────────────────────────────────

    [Fact(DisplayName = "Should open confirm dialog naming the user when reset button is clicked")]
    public void Click_ShouldOpenConfirmDialog_WhenResetButtonIsClicked()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.ResetUserPassword.PolicyName);
        var user = UserSummaryResponseFactory.Create(email: "reset-me@bowlneba.com");
        SetupSuccessResponse([user], totalItems: 1);
        var cut = _ctx.Render<UserListPage>();

        // Act
        cut.Find("button.users-reset").Click();

        // Assert
        cut.Markup.ShouldContain("Reset Password");
        cut.Markup.ShouldContain("reset-me@bowlneba.com");
    }

    [Fact(DisplayName = "Should close confirm dialog without resetting when cancelled")]
    public void CancelReset_ShouldCloseDialog_WhenCancelled()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.ResetUserPassword.PolicyName);
        var user = UserSummaryResponseFactory.Create();
        SetupSuccessResponse([user], totalItems: 1);
        var cut = _ctx.Render<UserListPage>();
        cut.Find("button.users-reset").Click();

        // Act
        cut.Find("button.confirm-action-modal-cancel").Click();

        // Assert - Strict mock with no ResetPasswordAsync setup: any call would throw, proving no reset was sent.
        cut.Markup.ShouldNotContain("Send \"");
    }

    [Fact(DisplayName = "Should show success toast when reset password succeeds")]
    public void ConfirmReset_ShouldShowSuccessToast_WhenResetSucceeds()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.ResetUserPassword.PolicyName);
        var user = UserSummaryResponseFactory.Create(userId: "01000000000000000000000099", email: "reset-me@bowlneba.com");
        SetupSuccessResponse([user], totalItems: 1);

        using var resetResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.NoContent
        };
        _mockApi
            .Setup(x => x.ResetPasswordAsync(
                It.Is<ResetPasswordRequest>(r => r.UserId == user.UserId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(resetResponse);

        var cut = _ctx.Render<UserListPage>();
        cut.Find("button.users-reset").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Success);
        cut.Markup.ShouldNotContain("Send \"");
    }

    [Fact(DisplayName = "Should show error toast when reset password fails")]
    public void ConfirmReset_ShouldShowErrorToast_WhenResetFails()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.ResetUserPassword.PolicyName);
        var user = UserSummaryResponseFactory.Create();
        SetupSuccessResponse([user], totalItems: 1);

        using var resetResponse = new StubApiResponse<object>
        {
            IsSuccessStatusCode = false,
            StatusCode = System.Net.HttpStatusCode.Forbidden
        };
        _mockApi
            .Setup(x => x.ResetPasswordAsync(It.IsAny<ResetPasswordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(resetResponse);

        var cut = _ctx.Render<UserListPage>();
        cut.Find("button.users-reset").Click();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Error);
    }

    // ── Edit link ────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show an edit link to the user's edit page when the caller holds EditUser")]
    public void Render_ShouldShowEditLink_WhenCallerHoldsEditUser()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.EditUser.PolicyName);
        var user = UserSummaryResponseFactory.Create(roles: ["Webmaster"]);
        SetupSuccessResponse([user], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Find("a.users-edit-link").GetAttribute("href").ShouldBe("/management/users/" + user.UserId + "/edit");
    }

    [Fact(DisplayName = "Should hide the edit link when the caller lacks EditUser")]
    public void Render_ShouldHideEditLink_WhenCallerLacksEditUser()
    {
        // Arrange
        SetupSuccessResponse([UserSummaryResponseFactory.Create(roles: ["Webmaster"])], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.FindAll("a.users-edit-link").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show the edit link on an Admin row")]
    public void Render_ShouldShowEditLink_ForAdminRow()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.EditUser.PolicyName);
        var user = UserSummaryResponseFactory.Create(roles: ["Admin"]);
        SetupSuccessResponse([user], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Find("a.users-edit-link").GetAttribute("href").ShouldBe("/management/users/" + user.UserId + "/edit");
    }

    // ── Create ───────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should put Create user in the page header for someone who may create users")]
    public void Render_ShouldShowCreateInHeader_WhenCallerHoldsCreateUser()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.CreateUser.PolicyName);
        SetupSuccessResponse([UserSummaryResponseFactory.Create()], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Find(".page-head-actions a.neba-btn-primary").GetAttribute("href").ShouldBe("/management/users/new");
    }

    [Fact(DisplayName = "Should not offer Create user to someone who may only view users")]
    public void Render_ShouldNotShowCreate_WhenCallerLacksCreateUser()
    {
        // Arrange
        SetupSuccessResponse([UserSummaryResponseFactory.Create()], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.FindAll("a[href='/management/users/new']").ShouldBeEmpty();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void NavigateToPage(int page) => Navigate($"/management/users?page={page}");

    private void Navigate(string address) => _ctx.Services.GetRequiredService<NavigationManager>().NavigateTo(address);

    private IRenderedComponent<UserListPage> RenderWithoutPause()
        => _ctx.Render<UserListPage>(parameters => parameters.Add(p => p.SearchDebounceMilliseconds, 0));

    private void SetupSuccessResponse(
        IReadOnlyCollection<UserSummaryResponse> users,
        int totalItems,
        int pageNumber = 1)
    {
        using var response = new StubApiResponse<PaginationResponse<UserSummaryResponse>>
        {
            IsSuccessStatusCode = true,
            StatusCode = System.Net.HttpStatusCode.OK,
            Content = new PaginationResponse<UserSummaryResponse>
            {
                Items = users,
                TotalItems = totalItems,
                PageNumber = pageNumber,
                PageSize = 20,
            }
        };

        _mockApi
            .Setup(x => x.ListUsersAsync(It.IsAny<string?>(), It.IsAny<bool?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }

    private void SetupFailureResponse(System.Net.HttpStatusCode statusCode)
    {
        using var response = new StubApiResponse<PaginationResponse<UserSummaryResponse>>
        {
            IsSuccessStatusCode = false,
            StatusCode = statusCode,
            Content = (PaginationResponse<UserSummaryResponse>?)null
        };

        _mockApi
            .Setup(x => x.ListUsersAsync(It.IsAny<string?>(), It.IsAny<bool?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }
}