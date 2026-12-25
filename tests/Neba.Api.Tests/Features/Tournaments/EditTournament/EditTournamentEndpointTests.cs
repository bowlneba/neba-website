using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Http;

using Neba.Api.Contracts.Tournaments.CreateTournament;
using Neba.Api.Contracts.Tournaments.EditTournament;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EditTournament;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.EditTournament;

[UnitTest]
[Component("Tournaments")]
public sealed class EditTournamentEndpointTests
{
    private static Action<DefaultHttpContext> AsCaller(Ulid? callerId = null)
        => ctx => ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(JwtRegisteredClaimNames.Sub, (callerId ?? Ulid.NewUlid()).ToString())], "test"));

    [Fact(DisplayName = "HandleAsync should map request fields to command and take the success branch when edit succeeds")]
    public async Task HandleAsync_ShouldMapRequestToCommandAndTakeSuccessBranch_WhenEditSucceeds()
    {
        // Arrange
        var tournamentId = TournamentId.New();
        var input = TournamentInputFactory.Create(name: "Updated Tournament");
        var request = new EditTournamentRequest { Id = tournamentId.Value.ToString(), Tournament = input };
        var ct = TestContext.Current.CancellationToken;

        EditTournamentCommand? capturedCommand = null;

        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        commandHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<EditTournamentCommand>(), ct))
            .Callback<EditTournamentCommand, CancellationToken>((c, _) => capturedCommand = c)
            .ReturnsAsync(EditTournamentResultFactory.Create());

        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(), commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(200);
        capturedCommand.ShouldNotBeNull();
        capturedCommand.TournamentId.ShouldBe(tournamentId);
        capturedCommand.Name.ShouldBe(input.Name);
        capturedCommand.TournamentType.ShouldBe(TournamentType.FromName(input.TournamentType));
        capturedCommand.StartDate.ShouldBe(input.StartDate);
        capturedCommand.EndDate.ShouldBe(input.EndDate);
        capturedCommand.StatsEligible.ShouldBe(input.StatsEligible);
        capturedCommand.EntryFee.ShouldBe(input.EntryFee);
        capturedCommand.NebaAddedMoney.ShouldBe(input.NebaAddedMoney);
        capturedCommand.BowlingCenterId.ShouldBeNull();
        capturedCommand.ExternalRegistrationUrl.ShouldBeNull();
        capturedCommand.Logo.ShouldBeNull();
        capturedCommand.PatternLengthCategory.ShouldBeNull();
        capturedCommand.PatternRatioCategory.ShouldBeNull();
    }

    [Theory(DisplayName = "HandleAsync should say whether the edit deleted the side cuts")]
    [InlineData(true, TestDisplayName = "Deleted")]
    [InlineData(false, TestDisplayName = "Kept")]
    public async Task HandleAsync_ShouldReturnSideCutsDeleted(bool deleted)
    {
        // Arrange
        var request = new EditTournamentRequest
        {
            Id = TournamentId.New().Value.ToString(),
            Tournament = TournamentInputFactory.Create()
        };
        var ct = TestContext.Current.CancellationToken;
        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        commandHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<EditTournamentCommand>(), ct))
            .ReturnsAsync(EditTournamentResultFactory.Create(deleted));
        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(), commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.Response.SideCutsDeleted.ShouldBe(deleted);
    }

    [Fact(DisplayName = "HandleAsync should map a supplied bowling center, and logo onto the command")]
    public async Task HandleAsync_ShouldMapBowlingCenterAndLogo_WhenSupplied()
    {
        // Arrange
        var logo = new TournamentLogoInput
        {
            Container = "tournament-logos",
            Path = "fall-classic/logo.png",
            ContentType = "image/png",
            SizeInBytes = 2048
        };
        var input = TournamentInputFactory.Create(
            bowlingCenterCertificationNumber: "12345",
            logo: logo);
        var request = new EditTournamentRequest { Id = TournamentId.New().Value.ToString(), Tournament = input };
        var ct = TestContext.Current.CancellationToken;

        EditTournamentCommand? capturedCommand = null;

        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        commandHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<EditTournamentCommand>(), ct))
            .Callback<EditTournamentCommand, CancellationToken>((c, _) => capturedCommand = c)
            .ReturnsAsync(EditTournamentResultFactory.Create());

        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(), commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        capturedCommand.ShouldNotBeNull();
        capturedCommand.BowlingCenterId.ShouldNotBeNull();
        capturedCommand.BowlingCenterId.Value.ShouldBe("12345");

        capturedCommand.Logo.ShouldNotBeNull();
        capturedCommand.Logo.Container.ShouldBe(logo.Container);
        capturedCommand.Logo.Path.ShouldBe(logo.Path);
        capturedCommand.Logo.ContentType.ShouldBe(logo.ContentType);
        capturedCommand.Logo.SizeInBytes.ShouldBe(logo.SizeInBytes);
    }

    [Fact(DisplayName = "HandleAsync should return 404 when the command returns a not-found error")]
    public async Task HandleAsync_ShouldReturn404_WhenCommandReturnsNotFoundError()
    {
        // Arrange
        var request = new EditTournamentRequest
        {
            Id = TournamentId.New().Value.ToString(),
            Tournament = TournamentInputFactory.Create()
        };
        var ct = TestContext.Current.CancellationToken;

        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        commandHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<EditTournamentCommand>(), ct))
            .ReturnsAsync(TournamentErrors.TournamentNotFound(TournamentId.New()));

        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(), commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }

    [Fact(DisplayName = "HandleAsync should return 422 when the command returns a validation error")]
    public async Task HandleAsync_ShouldReturn422_WhenCommandReturnsValidationError()
    {
        // Arrange
        var request = new EditTournamentRequest
        {
            Id = TournamentId.New().Value.ToString(),
            Tournament = TournamentInputFactory.Create()
        };
        var ct = TestContext.Current.CancellationToken;

        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        commandHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<EditTournamentCommand>(), ct))
            .ReturnsAsync(TournamentErrors.NoSeasonForDates(TournamentInputFactory.ValidStartDate, TournamentInputFactory.ValidEndDate));

        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(), commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(422);
    }

    [Fact(DisplayName = "HandleAsync should return 409 when the command returns a conflict error")]
    public async Task HandleAsync_ShouldReturn409_WhenCommandReturnsConflictError()
    {
        // Arrange
        var request = new EditTournamentRequest
        {
            Id = TournamentId.New().Value.ToString(),
            Tournament = TournamentInputFactory.Create()
        };
        var ct = TestContext.Current.CancellationToken;

        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        commandHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<EditTournamentCommand>(), ct))
            .ReturnsAsync(TournamentErrors.OilPatternNotFound(OilPatternId.New()));

        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(), commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(409);
    }

    [Fact(DisplayName = "Configure should register the EditTournament permission policy on the tournaments route")]
    public void Configure_ShouldRegisterEditTournamentPolicy_OnTournamentsRoute()
    {
        // Arrange
        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(), commandHandlerMock.Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("PUT");
        endpoint.Definition.Routes.ShouldContain(r => r.Contains("tournaments"), "should be under the /tournaments path");
        endpoint.Definition.PreBuiltUserPolicies.ShouldNotBeNull();
        endpoint.Definition.PreBuiltUserPolicies.ShouldContain(Neba.Api.Contracts.Security.Permissions.EditTournament.PolicyName);
    }

    [Fact(DisplayName = "HandleAsync should put the caller's user ID on the command")]
    public async Task HandleAsync_ShouldMapCaller_WhenCallerIsAuthenticated()
    {
        // Arrange
        var callerId = Ulid.NewUlid();
        var request = new EditTournamentRequest
        {
            Id = TournamentId.New().Value.ToString(),
            Tournament = TournamentInputFactory.Create()
        };
        var ct = TestContext.Current.CancellationToken;

        EditTournamentCommand? capturedCommand = null;
        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        commandHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<EditTournamentCommand>(), ct))
            .Callback<EditTournamentCommand, CancellationToken>((c, _) => capturedCommand = c)
            .ReturnsAsync(EditTournamentResultFactory.Create());

        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(callerId), commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        capturedCommand.ShouldNotBeNull();
        capturedCommand.CallerUserId.ShouldBe(callerId);
    }

    [Fact(DisplayName = "HandleAsync should return 401 when the caller has no user ID")]
    public async Task HandleAsync_ShouldReturn401_WhenCallerHasNoSubject()
    {
        // Arrange
        var request = new EditTournamentRequest
        {
            Id = TournamentId.New().Value.ToString(),
            Tournament = TournamentInputFactory.Create()
        };
        var ct = TestContext.Current.CancellationToken;

        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        var endpoint = Factory.Create<EditTournamentEndpoint>(commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(401);
    }

    [Fact(DisplayName = "HandleAsync should return 403 when the command returns a forbidden error")]
    public async Task HandleAsync_ShouldReturn403_WhenCommandReturnsForbiddenError()
    {
        // Arrange
        var request = new EditTournamentRequest
        {
            Id = TournamentId.New().Value.ToString(),
            Tournament = TournamentInputFactory.Create()
        };
        var ct = TestContext.Current.CancellationToken;

        var commandHandlerMock = new Mock<NebaMessaging.ICommandHandler<EditTournamentCommand, EditTournamentResult>>(MockBehavior.Strict);
        commandHandlerMock
            .Setup(h => h.HandleAsync(It.IsAny<EditTournamentCommand>(), ct))
            .ReturnsAsync(TournamentErrors.LogoChangeDenied);

        var endpoint = Factory.Create<EditTournamentEndpoint>(AsCaller(), commandHandlerMock.Object);

        // Act
        await endpoint.HandleAsync(request, ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(403);
    }
}