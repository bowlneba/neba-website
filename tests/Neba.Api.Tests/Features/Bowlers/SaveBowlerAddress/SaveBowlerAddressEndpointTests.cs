using ErrorOr;

using FastEndpoints;

using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.SaveBowlerAddress;

[UnitTest]
[Component("Bowlers")]
public sealed class SaveBowlerAddressEndpointTests
{
    private static Mock<Messaging.ICommandHandler<SaveBowlerAddressCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route that needs the Bowlers.VerifyAddresses permission")]
    public void Configure_ShouldRegisterPermissionProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<SaveBowlerAddressEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/bowlers/{bowlerId}/address");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:Bowlers.VerifyAddresses"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "A picked match should map to a command with the token and answer 204")]
    public async Task HandleAsync_ShouldSendMatchCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = BowlerId.New();
        var expected = SaveBowlerAddressCommandFactory.Create(bowlerId: id, unit: "2B");
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(expected, ct)).ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<SaveBowlerAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(
            SaveBowlerAddressRequestFactory.Create(id, SaveBowlerAddressInputFactory.Create(unit: "2B")), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        handler.VerifyAll();
    }

    [Fact(DisplayName = "A typed address should map to a command with the address and no token")]
    public async Task HandleAsync_ShouldSendTypedCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = BowlerId.New();
        var expected = SaveBowlerAddressCommandFactory.Create(
            bowlerId: id, cannotBeVerified: true,
            typed: TypedBowlerAddressFactory.Create(region: "ON", country: Country.Canada, postalCode: "K1A 0B1"));
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(expected, ct)).ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<SaveBowlerAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(
            SaveBowlerAddressRequestFactory.Create(id, SaveBowlerAddressInputFactory.Create(
                cannotBeVerified: true,
                typed: TypedAddressInputFactory.Create(region: "ON", country: Country.Canada, postalCode: "K1A 0B1"))),
            ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        handler.VerifyAll();
    }

    public static TheoryData<string, int> Failures => new()
    {
        { "NotFound", 404 },
        { "Conflict", 409 },
        { "Validation", 422 }
    };

    [Theory(DisplayName = "A failed command should answer with its status code")]
    [MemberData(nameof(Failures))]
    public async Task HandleAsync_ShouldAnswerWithErrorStatus(string kind, int statusCode)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = BowlerId.New();
        var error = kind switch
        {
            "NotFound" => BowlerErrors.NotFound(id),
            "Conflict" => BowlerErrors.AddressConcurrentChange,
            _ => AddressErrors.MatchNotValid
        };
        var handler = Handler();
        var expected = SaveBowlerAddressCommandFactory.Create(bowlerId: id);
        handler.Setup(h => h.HandleAsync(expected, ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<SaveBowlerAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SaveBowlerAddressRequestFactory.Create(id), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(statusCode);
    }
}
