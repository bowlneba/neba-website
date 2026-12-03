using ErrorOr;

using FastEndpoints;

using Neba.Api.Contacts.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;

namespace Neba.Api.Tests.Features.BowlingCenters.SaveBowlingCenterAddress;

[UnitTest]
[Component("BowlingCenters")]
public sealed class SaveBowlingCenterAddressEndpointTests
{
    private static Mock<Messaging.ICommandHandler<SaveBowlingCenterAddressCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route that needs the BowlingCenters.VerifyAddress permission")]
    public void Configure_ShouldRegisterPermissionProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<SaveBowlingCenterAddressEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/bowling-centers/{certificationNumber}/address");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:BowlingCenters.VerifyAddress"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "The request should map to the command and answer 204")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var expected = SaveBowlingCenterAddressCommandFactory.Create(unit: "2B");
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(expected, ct)).ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<SaveBowlingCenterAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(
            SaveBowlingCenterAddressRequestFactory.Create(address: SaveBowlingCenterAddressInputFactory.Create(unit: "2B")), ct);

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
        var error = kind switch
        {
            "NotFound" => BowlingCenterErrors.NotFound(BowlingCenterFactory.ValidCertificationNumber),
            "Conflict" => BowlingCenterErrors.AddressConcurrentChange,
            _ => AddressErrors.MatchNotValid
        };
        var expected = SaveBowlingCenterAddressCommandFactory.Create();
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(expected, ct)).ReturnsAsync(error);
        var endpoint = Factory.Create<SaveBowlingCenterAddressEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SaveBowlingCenterAddressRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(statusCode);
    }
}
