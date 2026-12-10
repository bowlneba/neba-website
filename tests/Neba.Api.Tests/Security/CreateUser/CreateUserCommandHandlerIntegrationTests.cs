using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Email;
using Neba.Api.Security;
using Neba.Api.Security.CreateUser;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Email;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.CreateUser;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class CreateUserCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string BaseUrl = "https://bowlneba.com";

    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly WebsiteSettings _websiteSettings = new() { BaseUrl = BaseUrl };
    private readonly FakeLogger<CreateUserCommandHandler> _logger = new();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private CreateUserCommandHandler CreateHandler(UserManager<ApplicationUser> userManager)
        => new(userManager, _emailSender.Object, _websiteSettings, _logger);

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager, params IReadOnlyCollection<string> roles)
    {
        var existingRoles = roleManager.Roles.Select(r => r.Name).ToHashSet();
        var missingRoles = roles.Where(role => !existingRoles.Contains(role));

        foreach (var role in missingRoles)
        {
            await roleManager.CreateAsync(new ApplicationRole(role));
        }
    }

    [Fact(DisplayName = "HandleAsync returns a non-empty Ulid when creation succeeds")]
    public async Task HandleAsync_ShouldReturnUserId_WhenCreationSucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var command = new CreateUserCommand
        {
            CallerPermissions = [],
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member]
        };

        await SeedRolesAsync(roleManager, command.Roles);
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Returns(Task.CompletedTask);

        // Act
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.UserId.ShouldNotBe(Ulid.Empty);
        result.Value.RolesAssigned.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync persists the user with EmailConfirmed=false")]
    public async Task HandleAsync_ShouldPersistUser_WithEmailConfirmedFalse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var command = new CreateUserCommand
        {
            CallerPermissions = [],
            Email = LoginRequestFactory.ValidEmail,
            UsbcId = "12345",
            PhoneNumber = "555-123-4567",
            Roles = [Roles.Member]
        };

        await SeedRolesAsync(roleManager, command.Roles);
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Returns(Task.CompletedTask);

        // Act
        await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        var stored = await userManager.FindByEmailAsync(command.Email);
        stored.ShouldNotBeNull();
        stored.EmailConfirmed.ShouldBeFalse();
        stored.Email.ShouldBe(command.Email);
        stored.UserName.ShouldBe(command.Email);
        stored.UsbcId.ShouldBe(command.UsbcId);
        stored.PhoneNumber.ShouldBe(command.PhoneNumber);
    }

    [Fact(DisplayName = "HandleAsync assigns the requested roles to the user")]
    public async Task HandleAsync_ShouldAssignRoles_WhenCreationSucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var command = new CreateUserCommand
        {
            CallerPermissions = [],
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member, Roles.Journalist]
        };

        await SeedRolesAsync(roleManager, command.Roles);
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Returns(Task.CompletedTask);

        // Act
        await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        var stored = await userManager.FindByEmailAsync(command.Email);
        stored.ShouldNotBeNull();
        var roles = await userManager.GetRolesAsync(stored);
        roles.ShouldBe([Roles.Member, Roles.Journalist], ignoreOrder: true);
    }

    [Fact(DisplayName = "HandleAsync logs an error and still succeeds when role assignment fails")]
    public async Task HandleAsync_ShouldLogErrorAndStillSucceed_WhenRoleAssignmentFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        // "MEMBER" normalizes to the same role as "Member" but is a distinct string, so
        // UserManager.AddToRolesAsync's Distinct() doesn't dedupe it — the second entry fails
        // with "UserAlreadyInRole" once the first has been assigned, exercising the real
        // IdentityResult failure path without mocking UserManager.
        var command = new CreateUserCommand
        {
            CallerPermissions = [],
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member, Roles.Member.ToUpperInvariant()]
        };

        await SeedRolesAsync(roleManager, Roles.Member);
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Returns(Task.CompletedTask);

        // Act
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.RolesAssigned.ShouldBeFalse();
        var logRecord = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        logRecord.Level.ShouldBe(LogLevel.Error);
        logRecord.Message.ShouldContain("Failed to assign role(s)");
        logRecord.Message.ShouldContain(result.Value.UserId.ToString());
    }

    [Fact(DisplayName = "HandleAsync stores added permissions as 'permission' claims and removed permissions as 'permission.denied' claims")]
    public async Task HandleAsync_ShouldStoreOverrides_WhenOverridesAreProvided()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var command = new CreateUserCommand
        {
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member],
            AddedPermissions = [Permissions.CreateSponsor.Value],
            RemovedPermissions = [Permissions.CreateArticle.Value],
            CallerPermissions = [Permissions.CreateSponsor.Value]
        };

        await SeedRolesAsync(roleManager, command.Roles);
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Returns(Task.CompletedTask);

        // Act
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.PermissionOverridesApplied.ShouldBeTrue();
        var stored = await userManager.FindByEmailAsync(command.Email);
        stored.ShouldNotBeNull();
        var claims = await userManager.GetClaimsAsync(stored);
        claims.ShouldContain(c => c.Type == Permissions.ClaimType && c.Value == Permissions.CreateSponsor.Value);
        claims.ShouldContain(c => c.Type == Permissions.DeniedClaimType && c.Value == Permissions.CreateArticle.Value);
    }

    [Fact(DisplayName = "HandleAsync returns Forbidden and creates no user when the caller adds a permission they do not hold")]
    public async Task HandleAsync_ShouldReturnForbiddenAndCreateNoUser_WhenAddedPermissionIsNotHeld()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var command = new CreateUserCommand
        {
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member],
            AddedPermissions = [Permissions.ClearCache.Value],
            CallerPermissions = [Permissions.CreateUser.Value]
        };

        // Act
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Forbidden);
        result.FirstError.Description.ShouldContain(Permissions.ClearCache.Value);
        (await userManager.FindByEmailAsync(command.Email)).ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync allows the caller to remove a permission they do not hold")]
    public async Task HandleAsync_ShouldAllowRemoval_WhenCallerDoesNotHoldPermission()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var command = new CreateUserCommand
        {
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member],
            RemovedPermissions = [Permissions.ClearCache.Value],
            CallerPermissions = []
        };

        await SeedRolesAsync(roleManager, command.Roles);
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Returns(Task.CompletedTask);

        // Act
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync returns a validation error and creates no user when a permission is both added and removed")]
    public async Task HandleAsync_ShouldReturnValidationError_WhenPermissionIsInBothSets()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var command = new CreateUserCommand
        {
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member],
            AddedPermissions = [Permissions.CreateUser.Value],
            RemovedPermissions = [Permissions.CreateUser.Value],
            CallerPermissions = [Permissions.CreateUser.Value]
        };

        // Act
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Validation);
        (await userManager.FindByEmailAsync(command.Email)).ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync sends an invite email with a set-password link")]
    public async Task HandleAsync_ShouldSendInviteEmail_WithSetPasswordLink()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var command = new CreateUserCommand
        {
            CallerPermissions = [],
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member]
        };

        await SeedRolesAsync(roleManager, command.Roles);
        EmailMessage? sentMessage = null;
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Callback<EmailMessage, CancellationToken>((message, _) => sentMessage = message)
            .Returns(Task.CompletedTask);

        // Act
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        sentMessage.ShouldNotBeNull();
        sentMessage.To.ShouldBe(command.Email);
        sentMessage.Subject.ShouldBe("You've been invited to BowlNEBA");
        sentMessage.HtmlBody.ShouldContain($"{BaseUrl}/account/set-password?userId={result.Value.UserId}&amp;token=");
        sentMessage.HtmlBody.ShouldContain("&amp;reason=invite");
    }

    [Fact(DisplayName = "HandleAsync issues an invite token only the invite provider accepts")]
    public async Task HandleAsync_ShouldIssueInviteProviderToken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var command = new CreateUserCommand
        {
            CallerPermissions = [],
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member]
        };

        await SeedRolesAsync(roleManager, command.Roles);
        EmailMessage? sentMessage = null;
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Callback<EmailMessage, CancellationToken>((message, _) => sentMessage = message)
            .Returns(Task.CompletedTask);

        // Act
        await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        sentMessage.ShouldNotBeNull();
        const string marker = "&amp;token=";
        var start = sentMessage.HtmlBody.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var end = sentMessage.HtmlBody.IndexOf('&', start, StringComparison.Ordinal);
        var token = System.Net.WebUtility.UrlDecode(sentMessage.HtmlBody[start..end]);
        var user = await userManager.FindByEmailAsync(command.Email);

        (await userManager.VerifyUserTokenAsync(
            user!, InviteTokenProvider.ProviderName, UserManager<ApplicationUser>.ResetPasswordTokenPurpose, token)).ShouldBeTrue();
        (await userManager.VerifyUserTokenAsync(
            user!, TokenOptions.DefaultProvider, UserManager<ApplicationUser>.ResetPasswordTokenPurpose, token)).ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync returns DuplicateEmail conflict when email already exists")]
    public async Task HandleAsync_ShouldReturnDuplicateEmailError_WhenEmailAlreadyRegistered()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var command = new CreateUserCommand
        {
            CallerPermissions = [],
            Email = LoginRequestFactory.ValidEmail,
            Roles = [Roles.Member]
        };

        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), ct))
            .Returns(Task.CompletedTask);

        using (var firstScope = fixture.CreateScope())
        {
            var firstManager = firstScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var firstRoleManager = firstScope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            await SeedRolesAsync(firstRoleManager, command.Roles);
            await CreateHandler(firstManager).HandleAsync(command, ct);
        }

        // Act
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("CreateUser.DuplicateEmail");
    }

    [Fact(DisplayName = "HandleAsync returns validation errors when email is invalid")]
    public async Task HandleAsync_ShouldReturnValidationErrors_WhenEmailIsInvalid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var command = new CreateUserCommand
        {
            CallerPermissions = [],
            Email = "not-an-email",
            Roles = [Roles.Member]
        };

        // Act
        var result = await CreateHandler(userManager).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Errors.ShouldAllBe(e => e.Type == ErrorOr.ErrorType.Validation);
        result.Errors.ShouldNotBeEmpty();
    }
}