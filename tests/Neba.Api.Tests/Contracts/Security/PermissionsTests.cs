using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Contracts.Security;

[UnitTest]
[Component("Api.Contracts")]
public sealed class PermissionsTests
{
    [Fact(DisplayName = "PolicyName should return Permission prefix followed by the permission value")]
    public void PolicyName_ShouldReturnPermissionPrefixedValue()
    {
        // Arrange
        var permission = Permissions.CreateArticle;

        // Act
        var policyName = permission.PolicyName;

        // Assert
        policyName.ShouldBe($"Permission:{permission.Value}");
    }

    [Fact(DisplayName = "ArticleManagementPermissions should contain CreateArticle")]
    public void ArticleManagementPermissions_ShouldContainCreateArticle()
    {
        // Arrange & Act
        var permissions = Permissions.ArticleManagementPermissions;

        // Assert
        permissions.ShouldContain(Permissions.CreateArticle);
    }

    [Fact(DisplayName = "ArticleManagementPermissions should contain EditArticle")]
    public void ArticleManagementPermissions_ShouldContainEditArticle()
    {
        // Arrange & Act
        var permissions = Permissions.ArticleManagementPermissions;

        // Assert
        permissions.ShouldContain(Permissions.EditArticle);
    }

    [Fact(DisplayName = "ArticleManagementPermissions should contain DeleteArticle")]
    public void ArticleManagementPermissions_ShouldContainDeleteArticle()
    {
        // Arrange & Act
        var permissions = Permissions.ArticleManagementPermissions;

        // Assert
        permissions.ShouldContain(Permissions.DeleteArticle);
    }

    [Fact(DisplayName = "ArticleManagementPermissions should only contain CreateArticle, EditArticle, and DeleteArticle")]
    public void ArticleManagementPermissions_ShouldOnlyContainCreateArticleEditArticleAndDeleteArticle()
    {
        // Arrange & Act
        var permissions = Permissions.ArticleManagementPermissions;

        // Assert
        permissions.Count.ShouldBe(3);
    }

    [Fact(DisplayName = "CanManageArticlesPolicyName should be CanManageArticles")]
    public void CanManageArticlesPolicyName_ShouldBeCanManageArticles()
    {
        // Arrange & Act
        const string policyName = Permissions.CanManageArticlesPolicyName;

        // Assert
        policyName.ShouldBe("CanManageArticles");
    }

    [Fact(DisplayName = "SponsorManagementPermissions should contain CreateSponsor")]
    public void SponsorManagementPermissions_ShouldContainCreateSponsor()
    {
        // Arrange & Act
        var permissions = Permissions.SponsorManagementPermissions;

        // Assert
        permissions.ShouldContain(Permissions.CreateSponsor);
    }

    [Fact(DisplayName = "SponsorManagementPermissions should contain EditSponsor")]
    public void SponsorManagementPermissions_ShouldContainEditSponsor()
    {
        // Arrange & Act
        var permissions = Permissions.SponsorManagementPermissions;

        // Assert
        permissions.ShouldContain(Permissions.EditSponsor);
    }

    [Fact(DisplayName = "SponsorManagementPermissions should only contain CreateSponsor and EditSponsor")]
    public void SponsorManagementPermissions_ShouldOnlyContainCreateSponsorAndEditSponsor()
    {
        // Arrange & Act
        var permissions = Permissions.SponsorManagementPermissions;

        // Assert
        permissions.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "CanManageSponsorsPolicyName should be CanManageSponsors")]
    public void CanManageSponsorsPolicyName_ShouldBeCanManageSponsors()
    {
        // Arrange & Act
        const string policyName = Permissions.CanManageSponsorsPolicyName;

        // Assert
        policyName.ShouldBe("CanManageSponsors");
    }

    [Fact(DisplayName = "ManageAdvancement should have the value Series.ManageAdvancement")]
    public void ManageAdvancement_ShouldHaveSeriesManageAdvancementValue()
    {
        // Arrange & Act
        var value = Permissions.ManageAdvancement.Value;

        // Assert
        value.ShouldBe("Series.ManageAdvancement");
    }

    [Fact(DisplayName = "FromValue should return ManageAdvancement for the value Series.ManageAdvancement")]
    public void FromValue_ShouldReturnManageAdvancement_WhenValueIsSeriesManageAdvancement()
    {
        // Arrange
        const string value = "Series.ManageAdvancement";

        // Act
        var permission = Permissions.FromValue(value);

        // Assert
        permission.ShouldBe(Permissions.ManageAdvancement);
    }

    [Fact(DisplayName = "List should contain ManageAdvancement once and give every permission a distinct value")]
    public void List_ShouldContainManageAdvancementOnceAndHaveDistinctValues()
    {
        // Arrange & Act
        var values = Permissions.List.Select(p => p.Value).ToList();

        // Assert
        values.Count(v => v == Permissions.ManageAdvancement.Value).ShouldBe(1);
        values.Distinct(StringComparer.Ordinal).Count().ShouldBe(values.Count);
    }

    [Fact(DisplayName = "MakeStageOfficial should have the value Series.MakeStageOfficial")]
    public void MakeStageOfficial_ShouldHaveSeriesMakeStageOfficialValue()
    {
        // Arrange

        // Act
        var value = Permissions.MakeStageOfficial.Value;

        // Assert
        value.ShouldBe("Series.MakeStageOfficial");
    }

    [Fact(DisplayName = "FromValue should return MakeStageOfficial for the value Series.MakeStageOfficial")]
    public void FromValue_ShouldReturnMakeStageOfficial_WhenValueIsSeriesMakeStageOfficial()
    {
        // Arrange

        // Act
        var permission = Permissions.FromValue("Series.MakeStageOfficial");

        // Assert
        permission.ShouldBe(Permissions.MakeStageOfficial);
    }

    [Theory(DisplayName = "FromValue should return the Series payout and Finale permissions for their values")]
    [InlineData("Series.ManagePayouts", TestDisplayName = "ManagePayouts")]
    [InlineData("Series.ManageFinale", TestDisplayName = "ManageFinale")]
    public void FromValue_ShouldReturnPayoutAndFinalePermissions(string value)
    {
        // Arrange

        // Act
        var permission = Permissions.FromValue(value);

        // Assert
        permission.Value.ShouldBe(value);
        Permissions.List.ShouldContain(permission);
    }

    [Fact(DisplayName = "SeriesAdvancementViewPermissions should hold EditSeries, MakeStageOfficial and ManageFinale")]
    public void SeriesAdvancementViewPermissions_ShouldHoldViewPermissions()
    {
        // Arrange

        // Act
        var permissions = Permissions.SeriesAdvancementViewPermissions;

        // Assert
        permissions.Count.ShouldBe(3);
        permissions.ShouldContain(Permissions.EditSeries);
        permissions.ShouldContain(Permissions.MakeStageOfficial);
        permissions.ShouldContain(Permissions.ManageFinale);
    }

    [Theory(DisplayName = "Each address permission should have its value and be listed")]
    [InlineData("Bowlers.ViewAddresses", TestDisplayName = "View bowler addresses")]
    [InlineData("Bowlers.VerifyAddresses", TestDisplayName = "Verify bowler addresses")]
    [InlineData("BowlingCenters.ViewCenters", TestDisplayName = "View bowling centers")]
    [InlineData("BowlingCenters.VerifyAddress", TestDisplayName = "Verify a center address")]
    [InlineData("BowlingCenters.EditLanes", TestDisplayName = "Edit a center's lanes")]
    public void FromValue_ShouldReturnAddressPermissions(string value)
    {
        // Arrange

        // Act
        var permission = Permissions.FromValue(value);

        // Assert
        permission.Value.ShouldBe(value);
        permission.PolicyName.ShouldBe($"Permission:{value}");
        Permissions.List.ShouldContain(permission);
    }

    [Theory(DisplayName = "Each tax and oil pattern permission should have its value and name and be listed")]
    [InlineData("Tax.ViewReadiness", "View Tax Readiness", TestDisplayName = "View tax readiness")]
    [InlineData("Tax.VerifyTin", "Verify TINs", TestDisplayName = "Verify TINs")]
    [InlineData("Tax.File", "File Tax Returns", TestDisplayName = "File tax returns")]
    [InlineData("Tax.EnterPay", "Enter Tax Pay", TestDisplayName = "Enter tax pay")]
    [InlineData("OilPatterns.View", "View Oil Patterns", TestDisplayName = "View oil patterns")]
    [InlineData("OilPatterns.Create", "Create Oil Patterns", TestDisplayName = "Create oil patterns")]
    [InlineData("OilPatterns.Edit", "Edit Oil Patterns", TestDisplayName = "Edit oil patterns")]
    [InlineData("OilPatterns.Delete", "Delete Oil Patterns", TestDisplayName = "Delete oil patterns")]
    public void FromValue_ShouldReturnNamedPermissions(string value, string name)
    {
        // Arrange

        // Act
        var permission = Permissions.FromValue(value);

        // Assert
        permission.Name.ShouldBe(name);
        permission.PolicyName.ShouldBe($"Permission:{value}");
        Permissions.List.ShouldContain(permission);
    }

    [Fact(DisplayName = "ViewMemberships should have its value and name and be listed")]
    public void FromValue_ShouldReturnViewMemberships()
    {
        // Arrange

        // Act
        var permission = Permissions.FromValue("Memberships.View");

        // Assert
        permission.Name.ShouldBe("View Memberships");
        permission.PolicyName.ShouldBe("Permission:Memberships.View");
        Permissions.List.ShouldContain(permission);
        permission.ShouldBe(Permissions.ViewMemberships);
    }

    [Fact(DisplayName = "AddressLookupPermissions should hold only the two verify permissions")]
    public void AddressLookupPermissions_ShouldHoldTheVerifyPermissions()
    {
        // Arrange

        // Act
        var permissions = Permissions.AddressLookupPermissions;

        // Assert
        permissions.ShouldBe([Permissions.VerifyBowlerAddresses, Permissions.VerifyBowlingCenterAddress], ignoreOrder: true);
        Permissions.CanLookUpAddressesPolicyName.ShouldBe("CanLookUpAddresses");
    }

    [Fact(DisplayName = "MfaPolicyName should return MfaPermission prefix followed by the permission value")]
    public void MfaPolicyName_ShouldReturnMfaPermissionPrefixedValue()
    {
        // Arrange
        var permission = Permissions.EditUser;

        // Act
        var policyName = permission.MfaPolicyName;

        // Assert
        policyName.ShouldBe($"MfaPermission:{permission.Value}");
    }

    [Fact(DisplayName = "TriggerBackgroundJobs should have the value BackgroundJobs.TriggerJobs and the name Trigger Background Jobs")]
    public void TriggerBackgroundJobs_ShouldHaveExpectedValueAndName()
    {
        // Arrange
        var permission = Permissions.TriggerBackgroundJobs;

        // Act
        var (value, name) = (permission.Value, permission.Name);

        // Assert
        value.ShouldBe("BackgroundJobs.TriggerJobs");
        name.ShouldBe("Trigger Background Jobs");
    }

    [Fact(DisplayName = "Permissions.List should contain TriggerBackgroundJobs, which gives Admin the permission")]
    public void PermissionsList_ShouldContainTriggerBackgroundJobs()
    {
        // Arrange

        // Act
        var permissions = Permissions.List;

        // Assert
        permissions.ShouldContain(Permissions.TriggerBackgroundJobs);
    }

    [Fact(DisplayName = "PrintFinalsReports should have its value and be listed")]
    public void PrintFinalsReports_ShouldBeListed()
    {
        // Arrange

        // Act
        var found = Permissions.FromValue("Tournaments.PrintFinalsReports");

        // Assert
        found.ShouldBe(Permissions.PrintFinalsReports);
        Permissions.List.ShouldContain(Permissions.PrintFinalsReports);
    }

    [Fact(DisplayName = "ManagePrizeList should have its value and be listed")]
    public void ManagePrizeList_ShouldBeListed()
    {
        // Arrange

        // Act
        var found = Permissions.FromValue("Tournaments.ManagePrizeList");

        // Assert
        found.ShouldBe(Permissions.ManagePrizeList);
        Permissions.List.ShouldContain(Permissions.ManagePrizeList);
    }

    [Fact(DisplayName = "ManageSideFunds should have its value and be listed")]
    public void ManageSideFunds_ShouldBeListed()
    {
        // Arrange

        // Act
        var found = Permissions.FromValue("Tournaments.ManageSideFunds");

        // Assert
        found.ShouldBe(Permissions.ManageSideFunds);
        Permissions.List.ShouldContain(Permissions.ManageSideFunds);
    }
}
