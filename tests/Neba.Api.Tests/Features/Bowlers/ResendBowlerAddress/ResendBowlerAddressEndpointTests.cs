using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ResendBowlerAddress;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.ResendBowlerAddress;

[UnitTest]
[Component("Bowlers")]
public sealed class ResendBowlerAddressEndpointTests
{
    private static Mock<Messaging.ICommandHandler<ResendBowlerAddressCommand, Success>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a POST route that needs the Bowlers.VerifyAddresses permission")]
    public void Configure_ShouldRegisterPermissionProtectedPostRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<ResendBowlerAddressEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("POST");
        endpoint.Definition.Routes.ShouldContain("/bowlers/{bowlerId}/address/software-sends");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Bowlers.VerifyAddresses"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "A queued send should answer 202")]
    public async Task HandleAsync_ShouldAnswer202()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = BowlerId.New();
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(ResendBowlerAddressCommandFactory.Create(id), ct))
            .ReturnsAsync(Result.Success);
        var endpoint = Factory.Create<ResendBowlerAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ResendBowlerAddressRequestFactory.Create(id), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(202);
    }

    public static TheoryData<string, int> Failures => new()
    {
        { "NotFound", 404 },
        { "Conflict", 409 }
    };

    [Theory(DisplayName = "A failed command should answer with its status code")]
    [MemberData(nameof(Failures))]
    public async Task HandleAsync_ShouldAnswerWithErrorStatus(string kind, int statusCode)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = BowlerId.New();
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(ResendBowlerAddressCommandFactory.Create(id), ct))
            .ReturnsAsync(kind == "NotFound" ? BowlerErrors.NotFound(id) : BowlerErrors.AddressSendNotRetryable);
        var endpoint = Factory.Create<ResendBowlerAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(ResendBowlerAddressRequestFactory.Create(id), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(statusCode);
    }
}
