using ErrorOr;

using FastEndpoints;

using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;

namespace Neba.Api.Tests.Features.BowlingCenters.SaveBowlingCenterLanes;

[UnitTest]
[Component("BowlingCenters")]
public sealed class SaveBowlingCenterLanesEndpointTests
{
    private static Mock<Messaging.ICommandHandler<SaveBowlingCenterLanesCommand, Updated>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a PUT route that needs the BowlingCenters.EditLanes permission")]
    public void Configure_ShouldRegisterPermissionProtectedPutRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<SaveBowlingCenterLanesEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain("/bowling-centers/{certificationNumber}/lanes");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:BowlingCenters.EditLanes"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "The request should map to the command and answer 204")]
    public async Task HandleAsync_ShouldSendCommand()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        SaveBowlingCenterLanesCommand? sent = null;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<SaveBowlingCenterLanesCommand>(), ct))
            .Callback<SaveBowlingCenterLanesCommand, CancellationToken>((command, _) => sent = command)
            .ReturnsAsync(Result.Updated);
        var endpoint = Factory.Create<SaveBowlingCenterLanesEndpoint>(handler.Object);
        var request = SaveBowlingCenterLanesRequestFactory.Create(lanes: SaveBowlingCenterLanesInputFactory.Create(
            version: 7, ranges: [LaneRangeInputFactory.Create(startLane: 27, endLane: 60, pinFallType: "SP")]));

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(204);
        var command = sent.ShouldNotBeNull();
        command.CertificationNumber.ShouldBe(BowlingCenterFactory.ValidCertificationNumber);
        command.Version.ShouldBe(7u);
        command.Ranges.ShouldBe([SaveBowlingCenterLanesCommandRangeFactory.Create(startLane: 27, endLane: 60, pinFallType: "SP")]);
    }

    public static TheoryData<string, int, int> Failures => new()
    {
        { "NotFound", 404, 0 },
        { "Conflict", 409, 1 },
        { "Validation", 422, 2 }
    };

    [Theory(DisplayName = "A failed command should answer with its status code and every message")]
    [MemberData(nameof(Failures))]
    public async Task HandleAsync_ShouldAnswerWithErrorStatus(string kind, int statusCode, int messages)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        List<Error> errors = kind switch
        {
            "NotFound" => [BowlingCenterErrors.NotFound(BowlingCenterFactory.ValidCertificationNumber)],
            "Conflict" => [BowlingCenterErrors.LanesConcurrentChange],
            _ => [LaneRangeErrors.StartLaneMustBeOdd(2, 10), LaneRangeErrors.EndLaneMustBeEven(13, 19)]
        };
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(It.IsAny<SaveBowlingCenterLanesCommand>(), ct)).ReturnsAsync(errors);
        var endpoint = Factory.Create<SaveBowlingCenterLanesEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(SaveBowlingCenterLanesRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(statusCode);
        endpoint.ValidationFailures.Count.ShouldBe(messages);
    }
}
