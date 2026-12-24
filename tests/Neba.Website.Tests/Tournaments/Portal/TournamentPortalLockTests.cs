using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalLock")]
public sealed class TournamentPortalLockTests
{
    private static readonly TournamentAreaCatalog Catalog = new(
    [
        TournamentAreaFactory.Create(path: "lanes", isPerSquad: true, permission: Permissions.ManageTournamentStatus),
        TournamentAreaFactory.Create(path: "scores", isPerSquad: true, permission: Permissions.EditTournament),
    ]);

    private static readonly TournamentAreaCatalog RealCatalog = TournamentAreaCatalog.Create();

    private static IReadOnlyList<(Type Page, string Route)> PortalPages()
        => [.. typeof(TournamentPortalHome).Assembly.GetTypes()
            .SelectMany(page => page.GetCustomAttributes<RouteAttribute>().Select(route => (Page: page, Route: route.Template)))
            .Where(entry => TournamentPortal.Contains(entry.Route))];

    private static List<AuthorizeAttribute> Lock(string route)
    {
        var endpoint = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse(route), order: 0);

        TournamentPortalConfiguration.Lock(endpoint, Catalog);

        return [.. endpoint.Metadata.OfType<AuthorizeAttribute>()];
    }

    [Theory(DisplayName = "A portal page should get the policy of the area that owns its address")]
    [InlineData("/tournaments/{Id}/portal/lanes", "Tournaments.ManageTournamentStatus", TestDisplayName = "The area's address")]
    [InlineData("tournaments/{Id}/Portal/Lanes", "Tournaments.ManageTournamentStatus", TestDisplayName = "No leading slash, another letter case")]
    [InlineData("/tournaments/{Id}/portal/squads/{SquadId}/lanes", "Tournaments.ManageTournamentStatus", TestDisplayName = "One squad's lanes")]
    [InlineData("/tournaments/{Id}/portal/squads/{SquadId}/scores", "Tournaments.EditTournament", TestDisplayName = "One squad's scores, with their own permission")]
    public void Lock_ShouldAddAreaPolicy_WhenAreaOwnsPage(string route, string permission)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(Permissions.FromValue(permission).PolicyName);
    }

    [Theory(DisplayName = "A portal page that no area owns should be refused to everyone")]
    [InlineData("/tournaments/{Id}/portal/other", TestDisplayName = "An unknown portal address")]
    [InlineData("/tournaments/{Id}/portal/lanes-export", TestDisplayName = "An address that only starts like an area")]
    [InlineData("/tournaments/{Id}/portal/squads/{SquadId}", TestDisplayName = "A squad with no area")]
    [InlineData("/tournament-portal/no-access/extra", TestDisplayName = "A page below no-access")]
    public void Lock_ShouldRefuseAll_WhenNoAreaOwnsPage(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(TournamentPortal.RefuseAllPolicy);
    }

    [Fact(DisplayName = "The overview should get the portal policy")]
    public void Lock_ShouldAddPortalPolicy_WhenPageIsOverview()
    {
        // Arrange
        // Act
        var attributes = Lock(TournamentPortal.HomeRoute);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(TournamentPortal.AccessPolicy);
    }

    [Fact(DisplayName = "The no-access page should ask for sign-in and nothing else")]
    public void Lock_ShouldAskForSignInOnly_WhenPageIsNoAccess()
    {
        // Arrange
        // Act
        var attributes = Lock(TournamentPortal.NoAccessRoute);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBeNull();
    }

    [Theory(DisplayName = "A page outside the portal should be left alone")]
    [InlineData("/tournaments/{Id}", TestDisplayName = "The public tournament page")]
    [InlineData("/tournaments/{Id}/edit", TestDisplayName = "The edit page")]
    [InlineData("/management", TestDisplayName = "The Management Portal")]
    public void Lock_ShouldLeavePageAlone_WhenOutsidePortal(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Every portal page should declare the policy the lock would give it")]
    public void PortalPages_ShouldDeclareTheirPolicy_WhenUnderPortal()
    {
        // Arrange
        var pages = PortalPages();

        // Act
        var wrong = pages.Where(entry =>
        {
            var attribute = entry.Page.GetCustomAttribute<AuthorizeAttribute>();

            if (attribute is null)
            {
                return true;
            }

            var expected = entry.Route switch
            {
                TournamentPortal.HomeRoute => TournamentPortal.AccessPolicy,
                TournamentPortal.NoAccessRoute => null,
                _ => TournamentPortal.TryRead(entry.Route, out _, out var areaPath)
                    && RealCatalog.FindOwner(areaPath) is { } owner ? owner.Permission.PolicyName : "a registered area",
            };

            return attribute.Policy != expected;
        }).Select(entry => $"{entry.Page.Name} ({entry.Route})");

        // Assert
        pages.Count.ShouldBeGreaterThanOrEqualTo(2);
        wrong.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Mapping the portal should lock the real pages and refuse every other portal address")]
    public void MapTournamentPortal_ShouldLockPagesAndRefuseRest_WhenPagesAreMapped()
    {
        // Arrange
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore();
        builder.Services.AddRoutingCore();
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddTournamentPortal(Catalog);

        // Never started, so there is nothing to stop.
        var app = builder.Build();
        var pages = app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

        // Act
        app.MapTournamentPortal(pages);

        // Assert
        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        // This catalog's lanes permission differs from the page's own, so finding it proves the lock added it.
        endpoints.Single(endpoint => endpoint.RoutePattern.RawText == "/tournaments/{Id}/portal/lanes")
            .Metadata.OfType<AuthorizeAttribute>()
            .Select(attribute => attribute.Policy)
            .ShouldContain(Permissions.ManageTournamentStatus.PolicyName);
        endpoints.Single(endpoint => endpoint.RoutePattern.RawText == TournamentPortal.HomeRoute + "/{**path}")
            .Metadata.OfType<AuthorizeAttribute>()
            .ShouldHaveSingleItem().Policy.ShouldBe(TournamentPortal.RefuseAllPolicy);
    }

    [Fact(DisplayName = "Every portal page should use the portal's layout")]
    public void PortalPages_ShouldUsePortalLayout_WhenUnderPortal()
    {
        // Arrange
        var pages = PortalPages();

        // Act
        var wrong = pages
            .Where(entry => entry.Page.GetCustomAttribute<LayoutAttribute>()?.LayoutType != typeof(TournamentPortalLayout))
            .Select(entry => entry.Page.Name);

        // Assert
        wrong.ShouldBeEmpty();
    }
}