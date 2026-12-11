using System.Security.Claims;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.GetUser;
using Neba.Api.Security.UpdateUser;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.UpdateUser;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class UpdateUserCommandHandlerTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    // The version each seeded account is at, as the website would have read it.
    private readonly Dictionary<Ulid, string> _versions = [];

    private async Task<ApplicationUser> SeedUserAsync(
        string email = "target@bowlneba.com", string? role = null, params Claim[] claims)
    {
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        var user = ApplicationUserFactory.Create(userName: email, email: email);
        await userManager.CreateAsync(user);

        if (role is not null)
        {
            if (await roleManager.FindByNameAsync(role) is null)
            {
                await roleManager.CreateAsync(new ApplicationRole(role));
            }

            await userManager.AddToRoleAsync(user, role);
        }

        if (claims.Length > 0)
        {
            await userManager.AddClaimsAsync(user, claims);
        }

        _versions[user.Id] = await ReadVersionAsync(user.Id);

        return user;
    }

    private async Task<string> ReadVersionAsync(Ulid userId)
    {
        await using var context = fixture.CreateDbContext();
        var user = await new GetUserQueryHandler(context)
            .HandleAsync(new GetUserQuery { UserId = userId }, TestContext.Current.CancellationToken);
        return user.Value.Version;
    }

    private async Task<List<(string Type, string Value)>> StoredClaimsAsync(Ulid userId, CancellationToken ct)
    {
        await using var context = fixture.CreateDbContext();
        var rows = await context.UserClaims.AsNoTracking().Where(c => c.UserId == userId).ToListAsync(ct);
        return [.. rows.Select(c => (c.ClaimType!, c.ClaimValue!))];
    }

    private readonly FakeLogger<UpdateUserCommandHandler> _logger = new();

    private UpdateUserCommandHandler CreateHandler()
        => new(fixture.CreateDbContext(), _logger);

    private UpdateUserCommand CreateCommand(
        Ulid userId,
        IReadOnlyCollection<string>? added = null,
        IReadOnlyCollection<string>? removed = null,
        Ulid? callerId = null,
        IReadOnlyCollection<string>? callerPermissions = null,
        string? version = null)
        => new()
        {
            UserId = userId,
            Version = version ?? _versions.GetValueOrDefault(userId, "no-such-user"),
            AddedPermissions = added ?? [],
            RemovedPermissions = removed ?? [],
            CallerUserId = callerId ?? Ulid.NewUlid(),
            CallerPermissions = callerPermissions ?? [.. Permissions.List.Select(p => p.Value)]
        };

    [Fact(DisplayName = "HandleAsync returns CannotEditOwnAccount when the caller is the target")]
    public async Task HandleAsync_ShouldReturnForbidden_WhenCallerIsTarget()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync();

        // Act
        var result = await CreateHandler().HandleAsync(CreateCommand(user.Id, callerId: user.Id), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(UpdateUserErrors.CannotEditOwnAccount);
    }

    [Fact(DisplayName = "HandleAsync returns UserNotFound when the target does not exist")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await CreateHandler().HandleAsync(CreateCommand(Ulid.NewUlid()), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(UpdateUserErrors.UserNotFound);
    }

    [Fact(DisplayName = "HandleAsync returns AdminOverridesNotAllowed when the target is an Admin")]
    public async Task HandleAsync_ShouldReturnConflict_WhenTargetIsAdmin()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var admin = await SeedUserAsync(role: Roles.Admin);

        // Act
        var result = await CreateHandler().HandleAsync(
            CreateCommand(admin.Id, removed: [Permissions.CreateArticle.Value]), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(UpdateUserErrors.AdminOverridesNotAllowed);
    }

    [Fact(DisplayName = "HandleAsync returns a validation error when a permission is unknown")]
    public async Task HandleAsync_ShouldReturnValidationError_WhenPermissionIsUnknown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync();

        // Act
        var result = await CreateHandler().HandleAsync(CreateCommand(user.Id, added: ["Not.Real"]), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Validation);
    }

    [Fact(DisplayName = "HandleAsync returns PermissionNotHeld naming a newly added permission the caller does not hold")]
    public async Task HandleAsync_ShouldReturnForbidden_WhenAddedPermissionIsNotHeld()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync();

        // Act
        var result = await CreateHandler().HandleAsync(
            CreateCommand(user.Id, added: [Permissions.ClearCache.Value], callerPermissions: [Permissions.EditUser.Value]), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Forbidden);
        result.FirstError.Description.ShouldContain(Permissions.ClearCache.Value);
        (await StoredClaimsAsync(user.Id, ct)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync returns PermissionNotHeld when lifting a removal of a permission the caller does not hold")]
    public async Task HandleAsync_ShouldReturnForbidden_WhenLiftedRemovalIsNotHeld()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync(claims: new Claim(Permissions.DeniedClaimType, Permissions.ClearCache.Value));

        // Act
        var result = await CreateHandler().HandleAsync(
            CreateCommand(user.Id, callerPermissions: [Permissions.EditUser.Value]), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Forbidden);
        (await StoredClaimsAsync(user.Id, ct)).ShouldContain((Permissions.DeniedClaimType, Permissions.ClearCache.Value));
    }

    [Fact(DisplayName = "HandleAsync succeeds when an existing added permission the caller does not hold is left unchanged")]
    public async Task HandleAsync_ShouldSucceed_WhenUnheldAddedPermissionIsUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync(claims: new Claim(Permissions.ClaimType, Permissions.ClearCache.Value));

        // Act
        var result = await CreateHandler().HandleAsync(
            CreateCommand(
                user.Id,
                added: [Permissions.ClearCache.Value],
                removed: [Permissions.CreateArticle.Value],
                callerPermissions: [Permissions.EditUser.Value]),
            ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await StoredClaimsAsync(user.Id, ct);
        stored.ShouldContain((Permissions.ClaimType, Permissions.ClearCache.Value));
        stored.ShouldContain((Permissions.DeniedClaimType, Permissions.CreateArticle.Value));

        var log = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        log.Level.ShouldBe(LogLevel.Information);
        log.Message.ShouldContain($"added [{Permissions.ClearCache.Value}]");
        log.Message.ShouldContain($"removed [{Permissions.CreateArticle.Value}]");
    }

    [Fact(DisplayName = "HandleAsync does not log when the requested overrides match the stored overrides")]
    public async Task HandleAsync_ShouldNotLog_WhenOverridesAreUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync(claims: new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value));

        // Act
        var result = await CreateHandler().HandleAsync(
            CreateCommand(user.Id, added: [Permissions.CreateArticle.Value]), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync stores the requested set and removes values that are no longer requested")]
    public async Task HandleAsync_ShouldApplyDiff()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync(
            "target@bowlneba.com",
            null,
            new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value),
            new Claim(Permissions.DeniedClaimType, Permissions.EditArticle.Value));

        // Act
        var result = await CreateHandler().HandleAsync(
            CreateCommand(
                user.Id,
                added: [Permissions.CreateSponsor.Value],
                removed: [Permissions.EditArticle.Value, Permissions.DeleteArticle.Value]),
            ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await StoredClaimsAsync(user.Id, ct);
        stored.Count.ShouldBe(3);
        stored.ShouldContain((Permissions.ClaimType, Permissions.CreateSponsor.Value));
        stored.ShouldContain((Permissions.DeniedClaimType, Permissions.EditArticle.Value));
        stored.ShouldContain((Permissions.DeniedClaimType, Permissions.DeleteArticle.Value));
    }

    [Fact(DisplayName = "HandleAsync clears every stored override when both sets are empty")]
    public async Task HandleAsync_ShouldClearOverrides_WhenSetsAreEmpty()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync(
            "target@bowlneba.com",
            null,
            new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value),
            new Claim(Permissions.DeniedClaimType, Permissions.EditArticle.Value));

        // Act
        var result = await CreateHandler().HandleAsync(CreateCommand(user.Id), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await StoredClaimsAsync(user.Id, ct)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync deletes a stored override whose value is no longer a known permission")]
    public async Task HandleAsync_ShouldDeleteRetiredStoredValue()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync(claims: new Claim(Permissions.ClaimType, "Retired.Permission"));

        // Act
        var result = await CreateHandler().HandleAsync(
            CreateCommand(user.Id, added: [Permissions.CreateArticle.Value]), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var stored = await StoredClaimsAsync(user.Id, ct);
        stored.ShouldBe([(Permissions.ClaimType, Permissions.CreateArticle.Value)]);
    }

    [Fact(DisplayName = "HandleAsync leaves other users' claims and non-permission claims alone")]
    public async Task HandleAsync_ShouldNotTouchOtherClaims()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync(claims: new Claim("something-else", "keep"));
        var other = await SeedUserAsync(
            email: "other@bowlneba.com", claims: new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value));

        // Act
        var result = await CreateHandler().HandleAsync(CreateCommand(user.Id), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await StoredClaimsAsync(user.Id, ct)).ShouldBe([("something-else", "keep")]);
        (await StoredClaimsAsync(other.Id, ct)).ShouldBe([(Permissions.ClaimType, Permissions.CreateArticle.Value)]);
    }

    [Fact(DisplayName = "HandleAsync refuses an edit made from an old version, and changes nothing")]
    public async Task HandleAsync_ShouldReturnConflict_WhenVersionIsOld()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync();
        var first = CreateCommand(user.Id, added: [Permissions.CreateArticle.Value]);
        (await CreateHandler().HandleAsync(first, ct)).IsError.ShouldBeFalse();

        // Act
        var result = await CreateHandler().HandleAsync(CreateCommand(user.Id, added: [Permissions.ClearCache.Value]), ct);

        // Assert
        result.FirstError.ShouldBe(UpdateUserErrors.UserChanged);
        (await StoredClaimsAsync(user.Id, ct)).ShouldBe([(Permissions.ClaimType, Permissions.CreateArticle.Value)]);
    }

    [Fact(DisplayName = "HandleAsync waits for a save in progress, then refuses an edit made from the version before it")]
    public async Task HandleAsync_ShouldReturnConflict_WhenAnotherSaveLandsFirst()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync();
        await using var other = fixture.CreateDbContext();
        await using var transaction = await other.Database.BeginTransactionAsync(ct);
        await other.Users
            .Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.ConcurrencyStamp, u => u.ConcurrencyStamp), ct);
        other.UserClaims.Add(new IdentityUserClaim<Ulid>
        {
            UserId = user.Id,
            ClaimType = Permissions.ClaimType,
            ClaimValue = Permissions.CreateArticle.Value
        });
        await other.SaveChangesAsync(ct);

        // Act
        var save = CreateHandler().HandleAsync(CreateCommand(user.Id, added: [Permissions.CreateSponsor.Value]), ct);
        await Task.Delay(TimeSpan.FromMilliseconds(500), ct);
        var finishedEarly = save.IsCompleted;
        await transaction.CommitAsync(ct);
        var result = await save;

        // Assert
        finishedEarly.ShouldBeFalse();
        result.FirstError.ShouldBe(UpdateUserErrors.UserChanged);
        (await StoredClaimsAsync(user.Id, ct)).ShouldBe([(Permissions.ClaimType, Permissions.CreateArticle.Value)]);
    }

    [Fact(DisplayName = "HandleAsync accepts an edit when the user signed in or mistyped a password after it was opened")]
    public async Task HandleAsync_ShouldSucceed_WhenOnlySessionStateChanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync();
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var target = (await userManager.FindByIdAsync(user.Id.ToString()))!;
        await RefreshTokenStore.StoreAsync(userManager, target, "refresh-token", AuthenticationMethods.PasswordOnly, null, TimeProvider.System);
        await userManager.AccessFailedAsync(target);

        // Act
        var result = await CreateHandler().HandleAsync(CreateCommand(user.Id, added: [Permissions.CreateArticle.Value]), ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync refuses an edit when the user accepted their invitation after it was opened")]
    public async Task HandleAsync_ShouldReturnConflict_WhenStatusChanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync();
        await using var context = fixture.CreateDbContext();
        await context.Users
            .Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.EmailConfirmed, u => !u.EmailConfirmed), ct);

        // Act
        var result = await CreateHandler().HandleAsync(CreateCommand(user.Id, added: [Permissions.CreateArticle.Value]), ct);

        // Assert
        result.FirstError.ShouldBe(UpdateUserErrors.UserChanged);
    }

    [Fact(DisplayName = "A sign-in that overlaps a permission save still stores its refresh token")]
    public async Task HandleAsync_ShouldNotFailAnOverlappingSignIn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var user = await SeedUserAsync();
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        // Loaded before the save, as a sign-in still checking the password would have.
        var signingIn = (await userManager.FindByIdAsync(user.Id.ToString()))!;
        (await CreateHandler().HandleAsync(CreateCommand(user.Id, added: [Permissions.CreateArticle.Value]), ct))
            .IsError.ShouldBeFalse();

        // Act
        await RefreshTokenStore.StoreAsync(userManager, signingIn, "refresh-token", AuthenticationMethods.PasswordOnly, null, TimeProvider.System);

        // Assert
        (await RefreshTokenStore.GetStoredJsonAsync(userManager, signingIn)).ShouldNotBeNull();
    }

    [Fact(DisplayName = "RefreshTokenStore throws when Identity could not save the change")]
    public async Task RefreshTokenStore_ShouldThrow_WhenSaveIsLost()
    {
        // Arrange
        var user = await SeedUserAsync();
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var stale = (await userManager.FindByIdAsync(user.Id.ToString()))!;
        await using var context = fixture.CreateDbContext();
        await context.Users
            .Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.ConcurrencyStamp, "moved-on"), TestContext.Current.CancellationToken);

        // Act
        var exception = await Record.ExceptionAsync(
            () => RefreshTokenStore.StoreAsync(userManager, stale, "refresh-token", AuthenticationMethods.PasswordOnly, null, TimeProvider.System));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>();
    }
}