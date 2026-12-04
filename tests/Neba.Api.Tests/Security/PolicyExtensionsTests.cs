using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security;

[UnitTest]
[Component("Security")]
public sealed class PolicyExtensionsTests
{
    [Theory(DisplayName = "AddNebaPolicies should succeed when caller has an article management permission")]
    [InlineData("News.CreateArticle")]
    [InlineData("News.EditArticle")]
    [InlineData("News.DeleteArticle")]
    public async Task AddNebaPolicies_ShouldSucceed_WhenCallerHasArticleManagementPermission(string permission)
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var identity = new ClaimsIdentity([new Claim(Permissions.ClaimType, permission)]);
        var principal = new ClaimsPrincipal(identity);

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanManageArticlesPolicyName);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "AddNebaPolicies should fail when caller has no article management permission")]
    public async Task AddNebaPolicies_ShouldFail_WhenCallerHasNoArticleManagementPermission()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var identity = new ClaimsIdentity([new Claim(Permissions.ClaimType, "News.UnrelatedPermission")]);
        var principal = new ClaimsPrincipal(identity);

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanManageArticlesPolicyName);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddNebaPolicies should succeed when caller has a sponsor management permission")]
    public async Task AddNebaPolicies_ShouldSucceed_WhenCallerHasSponsorManagementPermission()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var identity = new ClaimsIdentity([new Claim(Permissions.ClaimType, Permissions.EditSponsor.Value)]);
        var principal = new ClaimsPrincipal(identity);

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanManageSponsorsPolicyName);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "AddNebaPolicies should fail when caller has no sponsor management permission")]
    public async Task AddNebaPolicies_ShouldFail_WhenCallerHasNoSponsorManagementPermission()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var identity = new ClaimsIdentity([new Claim(Permissions.ClaimType, "Sponsors.UnrelatedPermission")]);
        var principal = new ClaimsPrincipal(identity);

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanManageSponsorsPolicyName);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Theory(DisplayName = "AddNebaPolicies should succeed for CanUploadTournamentLogo when caller has CreateTournament, EditTournament, or EditTournamentLogo")]
    [InlineData("Tournaments.CreateTournament")]
    [InlineData("Tournaments.EditTournament")]
    [InlineData("Tournaments.EditTournamentLogo")]
    public async Task AddNebaPolicies_ShouldSucceedForCanUploadTournamentLogo_WhenCallerHasUploadPermission(string permission)
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, permission)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanUploadTournamentLogoPolicyName);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "AddNebaPolicies should fail for CanUploadTournamentLogo when caller has no tournament logo permission")]
    public async Task AddNebaPolicies_ShouldFailForCanUploadTournamentLogo_WhenCallerHasNoLogoPermission()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, Permissions.ManageTournamentSponsors.Value)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanUploadTournamentLogoPolicyName);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddNebaPolicies should not satisfy CanManageTournaments with only EditTournamentLogo")]
    public async Task AddNebaPolicies_ShouldFailForCanManageTournaments_WhenCallerHasOnlyEditTournamentLogo()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, Permissions.EditTournamentLogo.Value)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanManageTournamentsPolicyName);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Theory(DisplayName = "AddNebaPolicies should succeed for CanUploadSeriesLogo when caller has CreateSeries, EditSeries, or EditSeriesLogo")]
    [InlineData("Series.CreateSeries")]
    [InlineData("Series.EditSeries")]
    [InlineData("Series.EditSeriesLogo")]
    public async Task AddNebaPolicies_ShouldSucceedForCanUploadSeriesLogo_WhenCallerHasUploadPermission(string permission)
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, permission)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanUploadSeriesLogoPolicyName);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "AddNebaPolicies should fail for CanUploadSeriesLogo when caller has only DeleteSeries")]
    public async Task AddNebaPolicies_ShouldFailForCanUploadSeriesLogo_WhenCallerHasNoLogoPermission()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, Permissions.DeleteSeries.Value)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanUploadSeriesLogoPolicyName);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Theory(DisplayName = "AddNebaPolicies should succeed for CanViewSeriesAdvancement when caller has EditSeries, MakeStageOfficial or ManageFinale")]
    [InlineData("Series.EditSeries", TestDisplayName = "EditSeries")]
    [InlineData("Series.MakeStageOfficial", TestDisplayName = "MakeStageOfficial")]
    [InlineData("Series.ManageFinale", TestDisplayName = "ManageFinale")]
    public async Task AddNebaPolicies_ShouldSucceedForCanViewSeriesAdvancement_WhenCallerHasViewPermission(string permission)
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, permission)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanViewSeriesAdvancementPolicyName);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "AddNebaPolicies should fail for CanViewSeriesAdvancement when caller has only ManageAdvancement")]
    public async Task AddNebaPolicies_ShouldFailForCanViewSeriesAdvancement_WhenCallerHasNoViewPermission()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, Permissions.ManageAdvancement.Value)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanViewSeriesAdvancementPolicyName);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddNebaPolicies should fail for CanViewSeriesAdvancement when caller has only ManagePayouts")]
    public async Task AddNebaPolicies_ShouldFailForCanViewSeriesAdvancement_WhenCallerHasOnlyManagePayouts()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, Permissions.ManagePayouts.Value)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanViewSeriesAdvancementPolicyName);

        // Assert
        result.Succeeded.ShouldBeFalse();
    }

    // The portal policy passes for a holder of any one module's permission, so an endpoint guarded by it would let
    // that person into every module. Only the website registers it. Do not "fix" this test by registering it here.
    [Fact(DisplayName = "AddNebaPolicies should not register the Management Portal policy")]
    public async Task AddNebaPolicies_ShouldNotRegisterManagementPortalPolicy_WhenCalled()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();

        // Act
        var policy = await policyProvider.GetPolicyAsync("CanAccessManagementPortal");

        // Assert
        policy.ShouldBeNull();
    }

    [Theory(DisplayName = "AddNebaPolicies should let only a caller with a verify permission look addresses up")]
    [InlineData("Bowlers.VerifyAddresses", true, TestDisplayName = "Verify bowler addresses")]
    [InlineData("BowlingCenters.VerifyAddress", true, TestDisplayName = "Verify a center address")]
    [InlineData("Bowlers.ViewAddresses", false, TestDisplayName = "View bowler addresses only")]
    [InlineData("BowlingCenters.ViewCenters", false, TestDisplayName = "View bowling centers only")]
    public async Task AddNebaPolicies_ShouldGateAddressLookup(string permission, bool succeeds)
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Permissions.ClaimType, permission)]));

        // Act
        var result = await authorizationService.AuthorizeAsync(principal, Permissions.CanLookUpAddressesPolicyName);

        // Assert
        result.Succeeded.ShouldBe(succeeds);
    }

    [Fact(DisplayName = "AddNebaPolicies should not register the website-only management portal policy")]
    public async Task AddNebaPolicies_ShouldNotRegisterThePortalPolicy()
    {
        // Arrange
        var provider = BuildAuthorizationServiceProvider();
        var policies = provider.GetRequiredService<IAuthorizationPolicyProvider>();

        // Act
        var policy = await policies.GetPolicyAsync("CanAccessManagementPortal");

        // Assert
        policy.ShouldBeNull();
    }

    private static ServiceProvider BuildAuthorizationServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorizationBuilder().AddNebaPolicies();
        return services.BuildServiceProvider();
    }
}