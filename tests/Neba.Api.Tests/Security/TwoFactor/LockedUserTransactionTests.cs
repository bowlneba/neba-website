using ErrorOr;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Database;
using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class LockedUserTransactionTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private static LockedUserTransaction CreateTransaction(IServiceScope scope)
        => new(scope.ServiceProvider.GetRequiredService<SecurityDbContext>());

    private async Task<Ulid> SeedUserAsync()
    {
        using var scope = fixture.CreateScope();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await Users(scope).CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();
        return user.Id;
    }

    private async Task<int> FailedCountAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        return (await Users(scope).FindByIdAsync(userId.ToString()))!.AccessFailedCount;
    }

    private static async Task<ErrorOr<Success>> CountFailureAsync(
        IServiceScope scope, Ulid userId, CancellationToken cancellationToken, Func<Task>? afterwards = null)
        => await CreateTransaction(scope).ExecuteAsync<Success>(
            userId,
            TwoFactorErrors.UserNotFound,
            async (user, _) =>
            {
                (await Users(scope).AccessFailedAsync(user)).Succeeded.ShouldBeTrue();

                if (afterwards is not null)
                {
                    await afterwards();
                }

                return TwoFactorErrors.IncorrectCode;
            },
            cancellationToken);

    [Fact(DisplayName = "ExecuteAsync returns the missing result and runs nothing when the user does not exist")]
    public async Task ExecuteAsync_ShouldReturnWhenMissing_WhenUserDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var ran = false;

        // Act
        var result = await CreateTransaction(scope).ExecuteAsync<Success>(
            Ulid.NewUlid(),
            TwoFactorErrors.UserNotFound,
            (_, _) =>
            {
                ran = true;
                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            },
            ct);

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.UserNotFound.Code);
        ran.ShouldBeFalse();
    }

    [Fact(DisplayName = "ExecuteAsync commits the work when it returns an error, so a counted failure is kept")]
    public async Task ExecuteAsync_ShouldCommit_WhenWorkReturnsAnError()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var userId = await SeedUserAsync();
        using var scope = fixture.CreateScope();

        // Act
        var result = await CountFailureAsync(scope, userId, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        (await FailedCountAsync(userId)).ShouldBe(1);
    }

    [Fact(DisplayName = "ExecuteAsync rolls everything back when the work throws")]
    public async Task ExecuteAsync_ShouldRollBack_WhenWorkThrows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var userId = await SeedUserAsync();
        using var scope = fixture.CreateScope();

        // Act
        var exception = await Record.ExceptionAsync(
            () => CountFailureAsync(scope, userId, ct, () => throw new InvalidOperationException("boom")));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
        (await FailedCountAsync(userId)).ShouldBe(0);
    }

    private async Task CountFailureInOwnScopeAsync(
        Ulid userId, CancellationToken cancellationToken, Func<Task>? afterwards = null)
    {
        using var scope = fixture.CreateScope();
        await CountFailureAsync(scope, userId, cancellationToken, afterwards);
    }

    [Fact(DisplayName = "Two requests for one user take turns, so both failures are counted")]
    public async Task ExecuteAsync_ShouldSerializeRequestsForOneUser()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var userId = await SeedUserAsync();
        using var firstHoldsTheLock = new SemaphoreSlim(0);
        using var releaseFirst = new SemaphoreSlim(0);

        var first = CountFailureInOwnScopeAsync(userId, ct, async () =>
        {
            firstHoldsTheLock.Release();
            await releaseFirst.WaitAsync(ct);
        });
        await firstHoldsTheLock.WaitAsync(ct);

        // Act
        var second = CountFailureInOwnScopeAsync(userId, ct);
        var finishedWhileLocked = await Task.WhenAny(second, Task.Delay(TimeSpan.FromMilliseconds(500), ct)) == second;
        releaseFirst.Release();
        await Task.WhenAll(first, second);

        // Assert
        finishedWhileLocked.ShouldBeFalse();
        (await FailedCountAsync(userId)).ShouldBe(2);
    }
}