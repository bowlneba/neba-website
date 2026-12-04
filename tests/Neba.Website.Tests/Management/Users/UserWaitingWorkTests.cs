using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.GetUserCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Management.Users;
using Neba.Website.Server.Services;

using Refit.Testing;

namespace Neba.Website.Tests.Management.Users;

[UnitTest]
[Component("Website.Management.Users.UserWaitingWork")]
public sealed class UserWaitingWorkTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly Mock<ISecurityApi> _mockApi = new(MockBehavior.Strict);

    public void Dispose() => _ctx.Dispose();

    private UserWaitingWork CreateSource()
    {
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);

        var executor = new ApiExecutor(stopwatch.Object, _ctx.Services.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance);

        return new UserWaitingWork(executor, _mockApi.Object);
    }

    private void SetupCounts(HttpStatusCode status, UserCountsResponse? counts)
    {
        using var response = new StubApiResponse<UserCountsResponse>
        {
            IsSuccessStatusCode = status == HttpStatusCode.OK,
            StatusCode = status,
            Content = counts
        };

        _mockApi.Setup(api => api.GetUserCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);
    }

    [Fact(DisplayName = "Should give one line for unaccepted invitations, linking to that list")]
    public async Task GetAsync_ShouldReturnInvitationLine_WhenCountsArrive()
    {
        // Arrange
        SetupCounts(HttpStatusCode.OK, UserCountsResponseFactory.Create(invitationsPending: 3));
        var source = CreateSource();

        // Act
        var result = await source.GetAsync(Xunit.TestContext.Current.CancellationToken);

        // Assert
        var line = result.Value.ShouldHaveSingleItem();
        line.Count.ShouldBe(3);
        line.Text.ShouldBe("invitations have not been accepted");
        line.Href.ShouldBe("/management/users?status=invited");
        source.Owner.ShouldBe(UsersModule.Module);
    }

    [Fact(DisplayName = "Should return the error when the counts cannot be read")]
    public async Task GetAsync_ShouldReturnError_WhenApiFails()
    {
        // Arrange
        SetupCounts(HttpStatusCode.InternalServerError, null);

        // Act
        var result = await CreateSource().GetAsync(Xunit.TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
    }
}
