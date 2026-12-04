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
        _mockApi.Verify(x => x.ListUsersAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── Loading state ────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show loading skeleton while API is pending")]
    public void Render_ShouldShowLoadingSkeleton_WhileLoading()
    {
        // Arrange
        _mockApi
            .Setup(x => x.ListUsersAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource<IApiResponse<PaginationResponse<UserSummaryResponse>>>().Task);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Markup.ShouldContain("aria-busy=\"true\"");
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

    // ── Empty state ──────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should show empty row when no users match the filter")]
    public void Render_ShouldShowEmptyRow_WhenNoUsersExist()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.Markup.ShouldContain("No users match");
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

    // ── Filtering ────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should filter rows by email substring")]
    public void Input_ShouldFilterRows_ByEmail()
    {
        // Arrange
        var match = UserSummaryResponseFactory.Create(email: "webmaster@bowlneba.com", roles: ["Webmaster"]);
        var other = UserSummaryResponseFactory.Create(email: "staffer@bowlneba.com", roles: ["Staff"]);
        SetupSuccessResponse([match, other], totalItems: 2);
        var cut = _ctx.Render<UserListPage>();

        // Act
        cut.Find("input.users-filter").Input("webmaster");

        // Assert
        cut.Markup.ShouldContain("webmaster@bowlneba.com");
        cut.Markup.ShouldNotContain("staffer@bowlneba.com");
    }

    [Fact(DisplayName = "Should filter rows by role substring")]
    public void Input_ShouldFilterRows_ByRole()
    {
        // Arrange
        var match = UserSummaryResponseFactory.Create(email: "a@bowlneba.com", roles: ["Webmaster"]);
        var other = UserSummaryResponseFactory.Create(email: "b@bowlneba.com", roles: ["Staff"]);
        SetupSuccessResponse([match, other], totalItems: 2);
        var cut = _ctx.Render<UserListPage>();

        // Act
        cut.Find("input.users-filter").Input("webmaster");

        // Assert
        cut.Markup.ShouldContain("a@bowlneba.com");
        cut.Markup.ShouldNotContain("b@bowlneba.com");
    }

    [Fact(DisplayName = "Should show no-match row when filter matches nothing")]
    public void Input_ShouldShowNoMatchRow_WhenFilterMatchesNothing()
    {
        // Arrange
        var user = UserSummaryResponseFactory.Create(email: "a@bowlneba.com", roles: ["Webmaster"]);
        SetupSuccessResponse([user], totalItems: 1);
        var cut = _ctx.Render<UserListPage>();

        // Act
        cut.Find("input.users-filter").Input("nomatch");

        // Assert
        cut.Markup.ShouldContain("No users match \"nomatch\".");
    }

    // ── Pagination ───────────────────────────────────────────────────────────

    [Fact(DisplayName = "Should call API with page 1 when no page parameter is provided")]
    public void OnInit_ShouldCallApi_WithPageOne_WhenNoPageParameter()
    {
        // Arrange
        SetupSuccessResponse([], totalItems: 0);

        // Act
        _ctx.Render<UserListPage>();

        // Assert
        _mockApi.Verify(
            x => x.ListUsersAsync(1, 20, It.IsAny<CancellationToken>()),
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
            x => x.ListUsersAsync(2, 20, It.IsAny<CancellationToken>()),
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

    [Fact(DisplayName = "Should hide the edit link on an Admin row")]
    public void Render_ShouldHideEditLink_ForAdminRow()
    {
        // Arrange
        _authContext.SetPolicies(Permissions.GetUsers.PolicyName, Permissions.EditUser.PolicyName);
        SetupSuccessResponse([UserSummaryResponseFactory.Create(roles: ["Admin"])], totalItems: 1);

        // Act
        var cut = _ctx.Render<UserListPage>();

        // Assert
        cut.FindAll("a.users-edit-link").ShouldBeEmpty();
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

    private void NavigateToPage(int page)
        => _ctx.Services
            .GetRequiredService<NavigationManager>()
            .NavigateTo($"http://localhost/management/users?page={page}");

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
            .Setup(x => x.ListUsersAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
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
            .Setup(x => x.ListUsersAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
    }
}