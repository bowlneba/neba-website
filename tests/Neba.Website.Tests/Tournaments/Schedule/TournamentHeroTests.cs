using Bunit;
using Bunit.TestDoubles;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Schedule;

namespace Neba.Website.Tests.Tournaments.Schedule;

[UnitTest]
[Component("Website.Tournaments.Schedule.TournamentHero")]
public sealed class TournamentHeroTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _authContext;

    public TournamentHeroTests()
    {
        _authContext = _ctx.AddAuthorization();
        _authContext.SetNotAuthorized();
        _ctx.Services.AddSingleton(TimeProvider.System);
    }

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should render the tournament type as a type badge")]
    public void Render_ShouldShowTypeBadge_WhenTournamentHasType()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create(tournamentType: "Doubles");

        // Act
        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament));

        // Assert
        var badge = cut.Find(".type-pill");
        badge.TextContent.Trim().ShouldBe("Doubles");
        badge.ClassList.ShouldContain("type-doubles");
    }

    [Fact(DisplayName = "Should render register CTA and status pill when registration is available")]
    public void Render_ShouldShowRegisterLink_WhenRegistrationUrlExists()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create();

        // Act
        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament));

        // Assert
        cut.Markup.ShouldContain("Register Now");
        cut.Markup.ShouldContain("Registration open");
        cut.Markup.ShouldContain(tournament.Name);
    }

    [Fact(DisplayName = "Should render disabled registration CTA when registration is unavailable")]
    public void Render_ShouldShowDisabledRegistration_WhenRegistrationUrlMissing()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create() with
        {
            RegistrationUrl = null,
        };

        // Act
        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament));

        // Assert
        cut.Markup.ShouldContain("Registration opens soon");
    }

    [Fact(DisplayName = "Should show sponsorship available and host TBA fallbacks when data missing")]
    public void Render_ShouldShowFallbackCopy_WhenSponsorAndHostMissing()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create() with
        {
            Sponsor = null,
            BowlingCenterName = null,
            BowlingCenterCity = null,
        };

        // Act
        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament));

        // Assert
        cut.Markup.ShouldContain("Sponsorship available");
        cut.Markup.ShouldContain("To be announced");
    }

    [Fact(DisplayName = "Should raise OnEditLogo with the tournament when the edit-logo button is clicked")]
    public async Task EditLogoButton_ShouldRaiseOnEditLogo_WhenClicked()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(Permissions.EditTournamentLogo.PolicyName);
        var tournament = SeasonTournamentViewModelFactory.Create();
        SeasonTournamentViewModel? raised = null;

        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament)
            .Add(p => p.OnEditLogo, t => raised = t));

        // Act
        await cut.Find("button.logo-edit-button").ClickAsync();

        // Assert
        raised.ShouldBe(tournament);
    }

    [Fact(DisplayName = "Should not render the edit-logo button when the caller lacks the policy")]
    public void EditLogoButton_ShouldNotRender_WhenPolicyNotSatisfied()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create();

        // Act
        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament));

        // Assert
        cut.FindAll("button.logo-edit-button").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Each side prize fund should show its total, and its sponsors when it has any")]
    public void Render_ShouldShowSidePrizeFunds()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create(sidePrizeFunds:
        [
            SeasonTournamentSidePrizeFundViewModelFactory.Create("Youth Prize Fund", 1300m, ["Acme Lanes", "Pro Shop Plus"]),
            SeasonTournamentSidePrizeFundViewModelFactory.Create("Senior Women", 250m, [])
        ]);

        // Act
        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament));

        // Assert
        cut.FindAll(".tournament-hero__fund").Select(p => p.TextContent.Trim()).ShouldBe(
            ["Youth Prize Fund $1,300, sponsored by Acme Lanes and Pro Shop Plus", "Senior Women $250"]);
    }

    [Fact(DisplayName = "A cancelled tournament should show no side prize fund")]
    public void Render_ShouldShowNoSidePrizeFunds_WhenCancelled()
    {
        // Arrange
        var tournament = SeasonTournamentViewModelFactory.Create(
            status: "Cancelled",
            sidePrizeFunds: [SeasonTournamentSidePrizeFundViewModelFactory.Create("Youth Prize Fund", 1300m, [])]);

        // Act
        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament));

        // Assert
        cut.FindAll(".tournament-hero__fund").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Should count the days to the start from the Eastern date")]
    [InlineData(0, "Next up · today")]
    [InlineData(1, "Next up · tomorrow")]
    [InlineData(7, "Next up · next week")]
    public void Render_ShouldCountFromEasternDate_WhenUtcIsAlreadyTomorrow(int daysAway, string expected)
    {
        // Arrange
        _ctx.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero)));
        var start = new DateOnly(2026, 12, 31).AddDays(daysAway);
        var tournament = SeasonTournamentViewModelFactory.Create(startDate: start, endDate: start);

        // Act
        var cut = _ctx.Render<TournamentHero>(parameters => parameters
            .Add(p => p.Tournament, tournament));

        // Assert
        cut.Find(".tournament-hero__eyebrow").TextContent.Trim().ShouldBe(expected);
    }
}
