using System.Text.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Authorization;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.Infrastructure.Authorization;

[UnitTest]
[Component("Security")]
public sealed class RecentTwoFactorCodeAuthorizationResultHandlerTests
{
    private static readonly AuthorizationPolicy Policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

    private readonly Mock<IAuthenticationService> _authentication = new(MockBehavior.Strict);

    private DefaultHttpContext CreateContext()
        => new()
        {
            RequestServices = new ServiceCollection().AddLogging().AddSingleton(_authentication.Object).BuildServiceProvider(),
            Response = { Body = new MemoryStream() }
        };

    private static async Task<JsonElement> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);

        return document.RootElement.Clone();
    }

    private static Task HandleAsync(HttpContext context, PolicyAuthorizationResult result)
        => new RecentTwoFactorCodeAuthorizationResultHandler().HandleAsync(_ => Task.CompletedTask, context, Policy, result);

    private static PolicyAuthorizationResult Forbidden(params IAuthorizationRequirement[] failed)
        => PolicyAuthorizationResult.Forbid(AuthorizationFailure.Failed(failed));

    [Fact(DisplayName = "HandleAsync should answer 403 with the problem code when only the two-factor requirement failed")]
    public async Task HandleAsync_ShouldAnswerWithTheProblemCode_WhenOnlyTheTwoFactorRequirementFailed()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await HandleAsync(context, Forbidden(new MfaRequirement()));

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        context.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        var body = await ReadBodyAsync(context);
        body.GetProperty("code").GetString().ShouldBe(AuthenticationMethods.RecentCodeRequiredProblemCode);
        body.GetProperty("status").GetInt32().ShouldBe(StatusCodes.Status403Forbidden);
        body.GetProperty("title").GetString().ShouldBe("Forbidden");
    }

    [Theory(DisplayName = "HandleAsync should leave a refusal for a missing permission to the default handler")]
    [InlineData(false, TestDisplayName = "Permission failed alone")]
    [InlineData(true, TestDisplayName = "Permission and two-factor requirement both failed")]
    public async Task HandleAsync_ShouldUseTheDefaultHandler_WhenThePermissionFailed(bool mfaFailedToo)
    {
        // Arrange
        var context = CreateContext();
        IAuthorizationRequirement[] failed = mfaFailedToo
            ? [new PermissionRequirement(Permissions.EditUser.Value), new MfaRequirement()]
            : [new PermissionRequirement(Permissions.EditUser.Value)];
        _authentication
            .Setup(a => a.ForbidAsync(context, null, null))
            .Returns(Task.CompletedTask);

        // Act
        await HandleAsync(context, Forbidden(failed));

        // Assert
        _authentication.Verify(a => a.ForbidAsync(context, null, null), Times.Once);
        context.Response.Body.Length.ShouldBe(0);
        context.Response.Headers.CacheControl.ToString().ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should leave a forbidden result with no failed requirement to the default handler")]
    public async Task HandleAsync_ShouldUseTheDefaultHandler_WhenNoRequirementIsNamed()
    {
        // Arrange
        var context = CreateContext();
        _authentication
            .Setup(a => a.ForbidAsync(context, null, null))
            .Returns(Task.CompletedTask);

        // Act
        await HandleAsync(context, PolicyAuthorizationResult.Forbid());

        // Assert
        _authentication.Verify(a => a.ForbidAsync(context, null, null), Times.Once);
        context.Response.Body.Length.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should challenge an unauthenticated caller")]
    public async Task HandleAsync_ShouldChallenge_WhenTheCallerIsNotSignedIn()
    {
        // Arrange
        var context = CreateContext();
        _authentication
            .Setup(a => a.ChallengeAsync(context, null, null))
            .Returns(Task.CompletedTask);

        // Act
        await HandleAsync(context, PolicyAuthorizationResult.Challenge());

        // Assert
        _authentication.Verify(a => a.ChallengeAsync(context, null, null), Times.Once);
        context.Response.Body.Length.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should continue the pipeline when authorization succeeded")]
    public async Task HandleAsync_ShouldCallNext_WhenAuthorizationSucceeded()
    {
        // Arrange
        var context = CreateContext();
        var nextCalled = false;

        // Act
        await new RecentTwoFactorCodeAuthorizationResultHandler().HandleAsync(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            context,
            Policy,
            PolicyAuthorizationResult.Success());

        // Assert
        nextCalled.ShouldBeTrue();
        context.Response.Body.Length.ShouldBe(0);
    }
}
