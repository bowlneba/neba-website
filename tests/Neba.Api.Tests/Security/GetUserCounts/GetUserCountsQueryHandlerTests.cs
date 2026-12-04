using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Security.Domain;
using Neba.Api.Security.GetUserCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.GetUserCounts;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class GetUserCountsQueryHandlerTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "HandleAsync returns zero when there are no users")]
    public async Task HandleAsync_ShouldReturnZero_WhenNoUsersExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = new GetUserCountsQueryHandler(fixture.CreateDbContext());

        // Act
        var counts = await handler.HandleAsync(new GetUserCountsQuery(), ct);

        // Assert
        counts.InvitationsPending.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync counts only the accounts whose invitation was not accepted")]
    public async Task HandleAsync_ShouldCountUnconfirmedUsers()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var (email, confirmed) in new[] { ("a@bowlneba.com", false), ("b@bowlneba.com", true), ("c@bowlneba.com", false) })
        {
            await userManager.CreateAsync(ApplicationUserFactory.Create(userName: email, email: email, emailConfirmed: confirmed));
        }

        var handler = new GetUserCountsQueryHandler(fixture.CreateDbContext());

        // Act
        var counts = await handler.HandleAsync(new GetUserCountsQuery(), ct);

        // Assert
        counts.InvitationsPending.ShouldBe(2);
    }
}
