using System.Security.Claims;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.Infrastructure;

[UnitTest]
[Component("Security")]
public sealed class SecurityRoleSeederTests
{
    private static Mock<RoleManager<ApplicationRole>> CreateRoleManagerMock()
    {
        var mock = new Mock<RoleManager<ApplicationRole>>(MockBehavior.Strict, Mock.Of<IRoleStore<ApplicationRole>>(), null!, null!, null!, null!);
        mock.SetupAllProperties();
        return mock;
    }

    // SeedAsync loops over every role in SecurityRoleSeeder.RolePermissions in a single call, so any test
    // exercising one role must also give the strict mock a no-op setup (role already exists with exactly
    // its expected claims) for every other role, or that role's FindByNameAsync call throws.
    private static void SetupRoleAlreadySynced(Mock<RoleManager<ApplicationRole>> mock, string roleName, IReadOnlyCollection<Permissions> permissions)
    {
        var role = ApplicationRoleFactory.Create(name: roleName);
        var claims = permissions
            .Select(p => new Claim(SecurityRoleSeeder.PermissionClaimType, p.Value))
            .ToList();

        mock.Setup(m => m.FindByNameAsync(roleName)).ReturnsAsync(role);
        mock.Setup(m => m.GetClaimsAsync(role)).ReturnsAsync(claims);
    }

    private static void SetupOtherRolesAlreadySynced(Mock<RoleManager<ApplicationRole>> mock, string roleUnderTest)
    {
        if (roleUnderTest != Roles.Admin)
        {
            SetupRoleAlreadySynced(mock, Roles.Admin, Permissions.List);
        }

        if (roleUnderTest != Roles.Webmaster)
        {
            SetupRoleAlreadySynced(mock, Roles.Webmaster,
            [
                Permissions.CreateUser, Permissions.EditUser, Permissions.ResetUserPassword, Permissions.GetUsers,
                Permissions.CreateArticle, Permissions.EditArticle, Permissions.DeleteArticle,
                Permissions.CreateSponsor, Permissions.EditSponsor,
                Permissions.EditHallOfFamePhoto,
                Permissions.CreateTournament, Permissions.EditTournament, Permissions.ManageTournamentSponsors, Permissions.EditTournamentLogo, Permissions.DeleteTournament, Permissions.ManageTournamentStatus, Permissions.SetLanePattern, Permissions.SetSideCuts, Permissions.ViewTournamentArtifacts, Permissions.UploadTournamentArtifacts, Permissions.EditTournamentArtifacts, Permissions.DeleteTournamentArtifacts, Permissions.ViewRegistrations, Permissions.ViewScores, Permissions.PrintFinalsReports, Permissions.ManagePrizeList, Permissions.ManageSideFunds, Permissions.ManageLineage,
                Permissions.CreateSeries, Permissions.EditSeries, Permissions.DeleteSeries, Permissions.EditSeriesLogo, Permissions.ManageAdvancement, Permissions.MakeStageOfficial, Permissions.ManagePayouts, Permissions.ManageFinale,
                Permissions.ViewBackgroundJobsDashboard, Permissions.TriggerBackgroundJobs, Permissions.RefreshDocument, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.VerifyBowlingCenterAddress, Permissions.EditBowlingCenterLanes, Permissions.ViewTaxReadiness, Permissions.VerifyTin, Permissions.FileTaxReturns, Permissions.EnterTaxPay, Permissions.ViewMemberships, Permissions.ViewOilPatterns, Permissions.CreateOilPatterns, Permissions.EditOilPatterns, Permissions.DeleteOilPatterns, Permissions.CreateFineTemplates, Permissions.EditFineTemplates, Permissions.DeleteFineTemplates, Permissions.ViewFines, Permissions.GiveFines, Permissions.EditFines, Permissions.DeleteFines, Permissions.WaiveFines, Permissions.RecordFinePayments]);
        }

        if (roleUnderTest != Roles.Manager)
        {
            SetupRoleAlreadySynced(mock, Roles.Manager, [Permissions.CreateArticle, Permissions.EditArticle, Permissions.DeleteArticle, Permissions.CreateSponsor, Permissions.EditSponsor, Permissions.EditHallOfFamePhoto, Permissions.CreateTournament, Permissions.EditTournament, Permissions.EditTournamentLogo, Permissions.ManageTournamentSponsors, Permissions.ManageTournamentStatus, Permissions.SetLanePattern, Permissions.SetSideCuts, Permissions.ViewTournamentArtifacts, Permissions.UploadTournamentArtifacts, Permissions.EditTournamentArtifacts, Permissions.DeleteTournamentArtifacts, Permissions.ViewRegistrations, Permissions.ViewScores, Permissions.PrintFinalsReports, Permissions.ManagePrizeList, Permissions.ManageSideFunds, Permissions.ManageLineage, Permissions.CreateSeries, Permissions.EditSeries, Permissions.DeleteSeries, Permissions.EditSeriesLogo, Permissions.MakeStageOfficial, Permissions.ManagePayouts, Permissions.ManageFinale, Permissions.ViewBackgroundJobsDashboard, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.VerifyBowlingCenterAddress, Permissions.EditBowlingCenterLanes, Permissions.ViewTaxReadiness, Permissions.VerifyTin, Permissions.FileTaxReturns, Permissions.EnterTaxPay, Permissions.ViewMemberships, Permissions.ViewOilPatterns, Permissions.CreateOilPatterns, Permissions.EditOilPatterns, Permissions.DeleteOilPatterns, Permissions.CreateFineTemplates, Permissions.EditFineTemplates, Permissions.DeleteFineTemplates, Permissions.ViewFines, Permissions.GiveFines, Permissions.EditFines, Permissions.DeleteFines, Permissions.WaiveFines, Permissions.RecordFinePayments]);
        }

        if (roleUnderTest != Roles.TournamentDirector)
        {
            SetupRoleAlreadySynced(mock, Roles.TournamentDirector, [Permissions.CreateTournament, Permissions.EditTournament, Permissions.EditTournamentLogo, Permissions.ManageTournamentSponsors, Permissions.ManageTournamentStatus, Permissions.SetLanePattern, Permissions.SetSideCuts, Permissions.ViewTournamentArtifacts, Permissions.UploadTournamentArtifacts, Permissions.EditTournamentArtifacts, Permissions.DeleteTournamentArtifacts, Permissions.ViewRegistrations, Permissions.ViewScores, Permissions.PrintFinalsReports, Permissions.ManagePrizeList, Permissions.ManageSideFunds, Permissions.ManageLineage, Permissions.MakeStageOfficial, Permissions.ManageFinale, Permissions.ViewBackgroundJobsDashboard, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.EditBowlingCenterLanes, Permissions.ViewOilPatterns, Permissions.CreateOilPatterns, Permissions.EditOilPatterns, Permissions.DeleteOilPatterns, Permissions.CreateFineTemplates, Permissions.EditFineTemplates, Permissions.DeleteFineTemplates, Permissions.ViewFines, Permissions.GiveFines, Permissions.EditFines, Permissions.DeleteFines, Permissions.WaiveFines, Permissions.RecordFinePayments]);
        }

        if (roleUnderTest != Roles.Journalist)
        {
            SetupRoleAlreadySynced(mock, Roles.Journalist, [Permissions.CreateArticle, Permissions.EditArticle, Permissions.DeleteArticle, Permissions.EditHallOfFamePhoto]);
        }

        if (roleUnderTest != Roles.Member)
        {
            SetupRoleAlreadySynced(mock, Roles.Member, []);
        }
    }

    [Fact(DisplayName = "SeedAsync should create the Admin role and add all permission claims when the role does not exist")]
    public async Task SeedAsync_ShouldCreateRoleAndAddAllPermissionClaims_WhenRoleDoesNotExist()
    {
        // Arrange
        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Admin);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Admin))
            .ReturnsAsync((ApplicationRole?)null);
        roleManagerMock
            .Setup(m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Admin)))
            .ReturnsAsync(IdentityResult.Success);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Admin)))
            .ReturnsAsync([]);

        foreach (var permission in Permissions.List)
        {
            roleManagerMock
                .Setup(m => m.AddClaimAsync(
                    It.Is<ApplicationRole>(r => r.Name == Roles.Admin),
                    It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType && c.Value == permission.Value)))
                .ReturnsAsync(IdentityResult.Success);
        }

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should not create the Admin role when it already exists")]
    public async Task SeedAsync_ShouldNotCreateRole_WhenRoleAlreadyExists()
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: Roles.Admin);
        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Admin);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Admin))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);

        foreach (var permission in Permissions.List)
        {
            roleManagerMock
                .Setup(m => m.AddClaimAsync(
                    existingRole,
                    It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType && c.Value == permission.Value)))
                .ReturnsAsync(IdentityResult.Success);
        }

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should not add or remove claims when the Admin role already has exactly the expected permission claims")]
    public async Task SeedAsync_ShouldNotAddOrRemoveClaims_WhenRoleAlreadyHasExactPermissionClaims()
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: Roles.Admin);
        var existingClaims = Permissions.List
            .Select(p => new Claim(SecurityRoleSeeder.PermissionClaimType, p.Value))
            .ToList();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Admin);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Admin))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync(existingClaims);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should remove a stale permission claim that is no longer in the Admin role's permissions list")]
    public async Task SeedAsync_ShouldRemoveStalePermissionClaim_WhenClaimIsNotInPermissionsList()
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: Roles.Admin);
        var staleClaim = new Claim(SecurityRoleSeeder.PermissionClaimType, "Obsolete");
        var existingClaims = Permissions.List
            .Select(p => new Claim(SecurityRoleSeeder.PermissionClaimType, p.Value))
            .Append(staleClaim)
            .ToList();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Admin);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Admin))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync(existingClaims);
        roleManagerMock
            .Setup(m => m.RemoveClaimAsync(existingRole, staleClaim))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should ignore existing claims whose claim type is not the permission claim type")]
    public async Task SeedAsync_ShouldIgnoreNonPermissionClaims_WhenSyncingClaims()
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: Roles.Admin);
        var unrelatedClaim = new Claim(ClaimTypes.Role, Roles.Admin);
        var existingClaims = Permissions.List
            .Select(p => new Claim(SecurityRoleSeeder.PermissionClaimType, p.Value))
            .Append(unrelatedClaim)
            .ToList();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Admin);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Admin))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync(existingClaims);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should create the Webmaster role and add exactly the CreateArticle, EditArticle, DeleteArticle, CreateSponsor, EditSponsor, EditHallOfFamePhoto, CreateTournament, EditTournament, EditTournamentLogo, ManageTournamentSponsors, DeleteTournament, ManageTournamentStatus, SetLanePattern, the four tournament artifact permissions, ViewRegistrations, ViewScores, PrintFinalsReports, ManagePrizeList, ManageSideFunds, ManageLineage, CreateSeries, EditSeries, DeleteSeries, EditSeriesLogo, ManageAdvancement, MakeStageOfficial, ManagePayouts, ManageFinale, CreateUser, EditUser, ResetUserPassword, GetUsers, ViewBackgroundJobsDashboard, TriggerBackgroundJobs, RefreshDocument, ViewBowlerAddresses, VerifyBowlerAddresses, ViewBowlingCenters, VerifyBowlingCenterAddress, EditBowlingCenterLanes, ViewTaxReadiness, VerifyTin, FileTaxReturns, EnterTaxPay, ViewMemberships, ViewOilPatterns, CreateOilPatterns, EditOilPatterns, DeleteOilPatterns, and the nine fine permission claims when the role does not exist")]
    public async Task SeedAsync_ShouldCreateWebmasterRoleAndAddExpectedClaims_WhenRoleDoesNotExist()
    {
        // Arrange
        var expectedPermissions = new[]
        {
            Permissions.CreateArticle,
            Permissions.EditArticle,
            Permissions.DeleteArticle,
            Permissions.CreateSponsor,
            Permissions.EditSponsor,
            Permissions.EditHallOfFamePhoto,
            Permissions.CreateTournament,
            Permissions.EditTournament,
            Permissions.EditTournamentLogo,
            Permissions.ManageTournamentSponsors,
            Permissions.DeleteTournament,
            Permissions.ManageTournamentStatus,
            Permissions.SetLanePattern,
            Permissions.SetSideCuts,
            Permissions.ViewTournamentArtifacts,
            Permissions.UploadTournamentArtifacts,
            Permissions.EditTournamentArtifacts,
            Permissions.DeleteTournamentArtifacts,
            Permissions.ViewRegistrations,
            Permissions.ViewScores, Permissions.PrintFinalsReports, Permissions.ManagePrizeList, Permissions.ManageSideFunds, Permissions.ManageLineage,
            Permissions.CreateSeries,
            Permissions.EditSeries,
            Permissions.DeleteSeries,
            Permissions.EditSeriesLogo,
            Permissions.ManageAdvancement,
            Permissions.MakeStageOfficial,
            Permissions.ManagePayouts,
            Permissions.ManageFinale,
            Permissions.CreateUser,
            Permissions.EditUser,
            Permissions.ResetUserPassword,
            Permissions.GetUsers,
            Permissions.ViewBackgroundJobsDashboard,
            Permissions.TriggerBackgroundJobs,
            Permissions.RefreshDocument,
            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses,
            Permissions.ViewBowlingCenters,
            Permissions.VerifyBowlingCenterAddress,
            Permissions.EditBowlingCenterLanes,
            Permissions.ViewTaxReadiness,
            Permissions.VerifyTin,
            Permissions.FileTaxReturns,
            Permissions.EnterTaxPay,
            Permissions.ViewMemberships,
            Permissions.ViewOilPatterns,
            Permissions.CreateOilPatterns,
            Permissions.EditOilPatterns,
            Permissions.DeleteOilPatterns,
            Permissions.CreateFineTemplates,
            Permissions.EditFineTemplates,
            Permissions.DeleteFineTemplates,
            Permissions.ViewFines,
            Permissions.GiveFines,
            Permissions.EditFines,
            Permissions.DeleteFines,
            Permissions.WaiveFines,
            Permissions.RecordFinePayments
        };

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Webmaster);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Webmaster))
            .ReturnsAsync((ApplicationRole?)null);
        roleManagerMock
            .Setup(m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Webmaster)))
            .ReturnsAsync(IdentityResult.Success);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Webmaster)))
            .ReturnsAsync([]);

        foreach (var permission in expectedPermissions)
        {
            roleManagerMock
                .Setup(m => m.AddClaimAsync(
                    It.Is<ApplicationRole>(r => r.Name == Roles.Webmaster),
                    It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType && c.Value == permission.Value)))
                .ReturnsAsync(IdentityResult.Success);
        }

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should create the Manager role and add exactly the CreateArticle, EditArticle, DeleteArticle, CreateSponsor, EditSponsor, EditHallOfFamePhoto, CreateTournament, EditTournament, EditTournamentLogo, ManageTournamentSponsors, ManageTournamentStatus, SetLanePattern, the four tournament artifact permissions, ViewRegistrations, ViewScores, PrintFinalsReports, ManagePrizeList, ManageSideFunds, ManageLineage, CreateSeries, EditSeries, DeleteSeries, EditSeriesLogo, MakeStageOfficial, ManagePayouts, ManageFinale, ViewBackgroundJobsDashboard, ViewBowlerAddresses, VerifyBowlerAddresses, ViewBowlingCenters, VerifyBowlingCenterAddress, EditBowlingCenterLanes, ViewTaxReadiness, VerifyTin, FileTaxReturns, EnterTaxPay, ViewMemberships, ViewOilPatterns, CreateOilPatterns, EditOilPatterns, DeleteOilPatterns, and the nine fine permission claims when the role does not exist")]
    public async Task SeedAsync_ShouldCreateManagerRoleAndAddExpectedClaims_WhenRoleDoesNotExist()
    {
        // Arrange
        var expectedPermissions = new[]
        {
            Permissions.CreateArticle,
            Permissions.EditArticle,
            Permissions.DeleteArticle,
            Permissions.CreateSponsor,
            Permissions.EditSponsor,
            Permissions.EditHallOfFamePhoto,
            Permissions.CreateTournament,
            Permissions.EditTournament,
            Permissions.EditTournamentLogo,
            Permissions.ManageTournamentSponsors,
            Permissions.ManageTournamentStatus,
            Permissions.SetLanePattern,
            Permissions.SetSideCuts,
            Permissions.ViewTournamentArtifacts,
            Permissions.UploadTournamentArtifacts,
            Permissions.EditTournamentArtifacts,
            Permissions.DeleteTournamentArtifacts,
            Permissions.ViewRegistrations,
            Permissions.ViewScores, Permissions.PrintFinalsReports, Permissions.ManagePrizeList, Permissions.ManageSideFunds, Permissions.ManageLineage,
            Permissions.CreateSeries,
            Permissions.EditSeries,
            Permissions.DeleteSeries,
            Permissions.EditSeriesLogo,
            Permissions.MakeStageOfficial,
            Permissions.ManagePayouts,
            Permissions.ManageFinale,
            Permissions.ViewBackgroundJobsDashboard,
            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses,
            Permissions.ViewBowlingCenters,
            Permissions.VerifyBowlingCenterAddress,
            Permissions.EditBowlingCenterLanes,
            Permissions.ViewTaxReadiness,
            Permissions.VerifyTin,
            Permissions.FileTaxReturns,
            Permissions.EnterTaxPay,
            Permissions.ViewMemberships,
            Permissions.ViewOilPatterns,
            Permissions.CreateOilPatterns,
            Permissions.EditOilPatterns,
            Permissions.DeleteOilPatterns,
            Permissions.CreateFineTemplates,
            Permissions.EditFineTemplates,
            Permissions.DeleteFineTemplates,
            Permissions.ViewFines,
            Permissions.GiveFines,
            Permissions.EditFines,
            Permissions.DeleteFines,
            Permissions.WaiveFines,
            Permissions.RecordFinePayments
        };

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Manager);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Manager))
            .ReturnsAsync((ApplicationRole?)null);
        roleManagerMock
            .Setup(m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Manager)))
            .ReturnsAsync(IdentityResult.Success);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Manager)))
            .ReturnsAsync([]);

        foreach (var permission in expectedPermissions)
        {
            roleManagerMock
                .Setup(m => m.AddClaimAsync(
                    It.Is<ApplicationRole>(r => r.Name == Roles.Manager),
                    It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType && c.Value == permission.Value)))
                .ReturnsAsync(IdentityResult.Success);
        }

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should remove a stale permission claim that is no longer in the Manager role's permissions list")]
    public async Task SeedAsync_ShouldRemoveStalePermissionClaim_WhenClaimIsNotInManagerPermissionsList()
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: Roles.Manager);
        var staleClaim = new Claim(SecurityRoleSeeder.PermissionClaimType, "Obsolete");
        var existingClaims = new[]
            {
                Permissions.CreateArticle,
                Permissions.EditArticle,
                Permissions.DeleteArticle,
                Permissions.CreateSponsor,
                Permissions.EditSponsor,
                Permissions.EditHallOfFamePhoto,
                Permissions.CreateTournament,
                Permissions.EditTournament,
                Permissions.EditTournamentLogo,
                Permissions.ManageTournamentSponsors,
                Permissions.ManageTournamentStatus,
                Permissions.SetLanePattern,
                Permissions.SetSideCuts,
                Permissions.ViewTournamentArtifacts,
                Permissions.UploadTournamentArtifacts,
                Permissions.EditTournamentArtifacts,
                Permissions.DeleteTournamentArtifacts,
                Permissions.ViewRegistrations,
                Permissions.ViewScores, Permissions.PrintFinalsReports, Permissions.ManagePrizeList, Permissions.ManageSideFunds, Permissions.ManageLineage,
                Permissions.CreateSeries,
                Permissions.EditSeries,
                Permissions.DeleteSeries,
                Permissions.EditSeriesLogo,
                Permissions.MakeStageOfficial,
                Permissions.ManagePayouts,
                Permissions.ManageFinale,
                Permissions.ViewBackgroundJobsDashboard,
                Permissions.ViewBowlerAddresses,
                Permissions.VerifyBowlerAddresses,
                Permissions.ViewBowlingCenters,
                Permissions.VerifyBowlingCenterAddress,
                Permissions.EditBowlingCenterLanes,
                Permissions.ViewTaxReadiness,
                Permissions.VerifyTin,
                Permissions.FileTaxReturns,
                Permissions.EnterTaxPay,
                Permissions.ViewMemberships,
                Permissions.ViewOilPatterns,
                Permissions.CreateOilPatterns,
                Permissions.EditOilPatterns,
                Permissions.DeleteOilPatterns,
                Permissions.CreateFineTemplates,
                Permissions.EditFineTemplates,
                Permissions.DeleteFineTemplates,
                Permissions.ViewFines,
                Permissions.GiveFines,
                Permissions.EditFines,
                Permissions.DeleteFines,
                Permissions.WaiveFines,
                Permissions.RecordFinePayments
            }
            .Select(p => new Claim(SecurityRoleSeeder.PermissionClaimType, p.Value))
            .Append(staleClaim)
            .ToList();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Manager);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Manager))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync(existingClaims);
        roleManagerMock
            .Setup(m => m.RemoveClaimAsync(existingRole, staleClaim))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should create the Tournament Director role and add exactly the CreateTournament, EditTournament, EditTournamentLogo, ManageTournamentSponsors, ManageTournamentStatus, SetLanePattern, the four tournament artifact permissions, ViewRegistrations, ViewScores, PrintFinalsReports, ManagePrizeList, ManageSideFunds, ManageLineage, MakeStageOfficial, ManageFinale, ViewBackgroundJobsDashboard, ViewBowlerAddresses, VerifyBowlerAddresses, ViewBowlingCenters, EditBowlingCenterLanes, ViewOilPatterns, CreateOilPatterns, EditOilPatterns, DeleteOilPatterns, and the nine fine permission claims when the role does not exist")]
    public async Task SeedAsync_ShouldCreateTournamentDirectorRoleAndAddExpectedClaims_WhenRoleDoesNotExist()
    {
        // Arrange
        var expectedPermissions = new[]
        {
            Permissions.CreateTournament,
            Permissions.EditTournament,
            Permissions.EditTournamentLogo,
            Permissions.ManageTournamentSponsors,
            Permissions.ManageTournamentStatus,
            Permissions.SetLanePattern,
            Permissions.SetSideCuts,
            Permissions.ViewTournamentArtifacts,
            Permissions.UploadTournamentArtifacts,
            Permissions.EditTournamentArtifacts,
            Permissions.DeleteTournamentArtifacts,
            Permissions.ViewRegistrations,
            Permissions.ViewScores, Permissions.PrintFinalsReports, Permissions.ManagePrizeList, Permissions.ManageSideFunds, Permissions.ManageLineage,
            Permissions.MakeStageOfficial,
            Permissions.ManageFinale,
            Permissions.ViewBackgroundJobsDashboard,
            Permissions.ViewBowlerAddresses,
            Permissions.VerifyBowlerAddresses,
            Permissions.ViewBowlingCenters,
            Permissions.EditBowlingCenterLanes,
            Permissions.ViewOilPatterns,
            Permissions.CreateOilPatterns,
            Permissions.EditOilPatterns,
            Permissions.DeleteOilPatterns,
            Permissions.CreateFineTemplates,
            Permissions.EditFineTemplates,
            Permissions.DeleteFineTemplates,
            Permissions.ViewFines,
            Permissions.GiveFines,
            Permissions.EditFines,
            Permissions.DeleteFines,
            Permissions.WaiveFines,
            Permissions.RecordFinePayments
        };

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.TournamentDirector);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.TournamentDirector))
            .ReturnsAsync((ApplicationRole?)null);
        roleManagerMock
            .Setup(m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == Roles.TournamentDirector)))
            .ReturnsAsync(IdentityResult.Success);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(It.Is<ApplicationRole>(r => r.Name == Roles.TournamentDirector)))
            .ReturnsAsync([]);

        foreach (var permission in expectedPermissions)
        {
            roleManagerMock
                .Setup(m => m.AddClaimAsync(
                    It.Is<ApplicationRole>(r => r.Name == Roles.TournamentDirector),
                    It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType && c.Value == permission.Value)))
                .ReturnsAsync(IdentityResult.Success);
        }

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should remove a stale permission claim that is no longer in the Tournament Director role's permissions list")]
    public async Task SeedAsync_ShouldRemoveStalePermissionClaim_WhenClaimIsNotInTournamentDirectorPermissionsList()
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: Roles.TournamentDirector);
        var staleClaim = new Claim(SecurityRoleSeeder.PermissionClaimType, Permissions.EditSponsor.Value);
        var existingClaims = new[] { Permissions.CreateTournament, Permissions.EditTournament, Permissions.EditTournamentLogo, Permissions.ManageTournamentSponsors, Permissions.ManageTournamentStatus, Permissions.SetLanePattern, Permissions.SetSideCuts, Permissions.ViewTournamentArtifacts, Permissions.UploadTournamentArtifacts, Permissions.EditTournamentArtifacts, Permissions.DeleteTournamentArtifacts, Permissions.ViewRegistrations, Permissions.ViewScores, Permissions.PrintFinalsReports, Permissions.ManagePrizeList, Permissions.ManageSideFunds, Permissions.ManageLineage, Permissions.MakeStageOfficial, Permissions.ManageFinale, Permissions.ViewBackgroundJobsDashboard, Permissions.ViewBowlerAddresses, Permissions.VerifyBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.EditBowlingCenterLanes, Permissions.ViewOilPatterns, Permissions.CreateOilPatterns, Permissions.EditOilPatterns, Permissions.DeleteOilPatterns, Permissions.CreateFineTemplates, Permissions.EditFineTemplates, Permissions.DeleteFineTemplates, Permissions.ViewFines, Permissions.GiveFines, Permissions.EditFines, Permissions.DeleteFines, Permissions.WaiveFines, Permissions.RecordFinePayments }
            .Select(p => new Claim(SecurityRoleSeeder.PermissionClaimType, p.Value))
            .Append(staleClaim)
            .ToList();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.TournamentDirector);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.TournamentDirector))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync(existingClaims);
        roleManagerMock
            .Setup(m => m.RemoveClaimAsync(existingRole, staleClaim))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should create the Journalist role and add exactly the CreateArticle, EditArticle, DeleteArticle, and EditHallOfFamePhoto permission claims when the role does not exist")]
    public async Task SeedAsync_ShouldCreateJournalistRoleAndAddExpectedClaims_WhenRoleDoesNotExist()
    {
        // Arrange
        var expectedPermissions = new[]
        {
            Permissions.CreateArticle,
            Permissions.EditArticle,
            Permissions.DeleteArticle,
            Permissions.EditHallOfFamePhoto
        };

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Journalist);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Journalist))
            .ReturnsAsync((ApplicationRole?)null);
        roleManagerMock
            .Setup(m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Journalist)))
            .ReturnsAsync(IdentityResult.Success);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Journalist)))
            .ReturnsAsync([]);

        foreach (var permission in expectedPermissions)
        {
            roleManagerMock
                .Setup(m => m.AddClaimAsync(
                    It.Is<ApplicationRole>(r => r.Name == Roles.Journalist),
                    It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType && c.Value == permission.Value)))
                .ReturnsAsync(IdentityResult.Success);
        }

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should remove a stale permission claim that is no longer in the Journalist role's permissions list")]
    public async Task SeedAsync_ShouldRemoveStalePermissionClaim_WhenClaimIsNotInJournalistPermissionsList()
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: Roles.Journalist);
        var staleClaim = new Claim(SecurityRoleSeeder.PermissionClaimType, Permissions.EditSponsor.Value);
        var existingClaims = new[] { Permissions.CreateArticle, Permissions.EditArticle, Permissions.DeleteArticle, Permissions.EditHallOfFamePhoto }
            .Select(p => new Claim(SecurityRoleSeeder.PermissionClaimType, p.Value))
            .Append(staleClaim)
            .ToList();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Journalist);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Journalist))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync(existingClaims);
        roleManagerMock
            .Setup(m => m.RemoveClaimAsync(existingRole, staleClaim))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "SeedAsync should create the Member role and add no permission claims when the role does not exist")]
    public async Task SeedAsync_ShouldCreateMemberRoleAndAddNoPermissionClaims_WhenRoleDoesNotExist()
    {
        // Arrange
        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Member);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Member))
            .ReturnsAsync((ApplicationRole?)null);
        roleManagerMock
            .Setup(m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Member)))
            .ReturnsAsync(IdentityResult.Success);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Member)))
            .ReturnsAsync([]);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        roleManagerMock.VerifyAll();
    }

    [Fact(DisplayName = "Permissions.List should contain ManageAdvancement, which gives Admin the permission")]
    public void PermissionsList_ShouldContainManageAdvancement()
    {
        // Arrange & Act
        var permissions = Permissions.List;

        // Assert
        permissions.ShouldContain(Permissions.ManageAdvancement);
    }

    [Theory(DisplayName = "SeedAsync should add the ManageAdvancement claim only to Admin and Webmaster")]
    [InlineData(Roles.Admin, true)]
    [InlineData(Roles.Webmaster, true)]
    [InlineData(Roles.Manager, false)]
    [InlineData(Roles.TournamentDirector, false)]
    [InlineData(Roles.Journalist, false)]
    [InlineData(Roles.Member, false)]
    public async Task SeedAsync_ShouldAddManageAdvancementClaimOnlyToAdminAndWebmaster(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        if (expectedToHold)
        {
            addedClaimValues.ShouldContain(Permissions.ManageAdvancement.Value);
        }
        else
        {
            addedClaimValues.ShouldNotContain(Permissions.ManageAdvancement.Value);
        }
    }

    [Theory(DisplayName = "SeedAsync should add the MakeStageOfficial claim to Admin, Webmaster, Manager and Tournament Director only")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager holds it")]
    [InlineData(Roles.TournamentDirector, true, TestDisplayName = "Tournament Director holds it")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
    public async Task SeedAsync_ShouldAddMakeStageOfficialClaimOnlyToStaffRoles(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        if (expectedToHold)
        {
            addedClaimValues.ShouldContain(Permissions.MakeStageOfficial.Value);
        }
        else
        {
            addedClaimValues.ShouldNotContain(Permissions.MakeStageOfficial.Value);
        }
    }

    [Theory(DisplayName = "SeedAsync should add the ManagePayouts claim to Admin, Webmaster and Manager only")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager holds it")]
    [InlineData(Roles.TournamentDirector, false, TestDisplayName = "Tournament Director does not hold it")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
    public async Task SeedAsync_ShouldAddManagePayoutsClaimOnlyToAdminWebmasterAndManager(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        if (expectedToHold)
        {
            addedClaimValues.ShouldContain(Permissions.ManagePayouts.Value);
        }
        else
        {
            addedClaimValues.ShouldNotContain(Permissions.ManagePayouts.Value);
        }
    }

    [Theory(DisplayName = "SeedAsync should add the tax claims to Admin, Webmaster and Manager only")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager holds it")]
    [InlineData(Roles.TournamentDirector, false, TestDisplayName = "Tournament Director does not hold it")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
    public async Task SeedAsync_ShouldAddTaxClaimsOnlyToAdminWebmasterAndManager(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        if (expectedToHold)
        {
            addedClaimValues.ShouldContain(Permissions.ViewTaxReadiness.Value);
            addedClaimValues.ShouldContain(Permissions.VerifyTin.Value);
            addedClaimValues.ShouldContain(Permissions.EnterTaxPay.Value);
        }
        else
        {
            addedClaimValues.ShouldNotContain(Permissions.ViewTaxReadiness.Value);
            addedClaimValues.ShouldNotContain(Permissions.VerifyTin.Value);
            addedClaimValues.ShouldNotContain(Permissions.EnterTaxPay.Value);
        }
    }

    [Theory(DisplayName = "SeedAsync should add the ViewMemberships claim to Admin, Webmaster and Manager only")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager holds it")]
    [InlineData(Roles.TournamentDirector, false, TestDisplayName = "Tournament Director does not hold it")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
    public async Task SeedAsync_ShouldAddViewMembershipsClaimOnlyToAdminWebmasterAndManager(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        if (expectedToHold)
        {
            addedClaimValues.ShouldContain(Permissions.ViewMemberships.Value);
        }
        else
        {
            addedClaimValues.ShouldNotContain(Permissions.ViewMemberships.Value);
        }
    }

    [Theory(DisplayName = "SeedAsync should add the ManageFinale claim to Admin, Webmaster, Manager and Tournament Director only")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager holds it")]
    [InlineData(Roles.TournamentDirector, true, TestDisplayName = "Tournament Director holds it")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
    public async Task SeedAsync_ShouldAddManageFinaleClaimOnlyToStaffRoles(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        if (expectedToHold)
        {
            addedClaimValues.ShouldContain(Permissions.ManageFinale.Value);
        }
        else
        {
            addedClaimValues.ShouldNotContain(Permissions.ManageFinale.Value);
        }
    }

    [Theory(DisplayName = "SeedAsync should add the oil pattern, lane pattern and registration claims to Admin, Webmaster, Manager and Tournament Director only")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds them")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds them")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager holds them")]
    [InlineData(Roles.TournamentDirector, true, TestDisplayName = "Tournament Director holds them")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold them")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold them")]
    public async Task SeedAsync_ShouldAddOilPatternClaimsOnlyToStaffRoles(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        addedClaimValues.Contains(Permissions.ViewOilPatterns.Value).ShouldBe(expectedToHold);
        addedClaimValues.Contains(Permissions.CreateOilPatterns.Value).ShouldBe(expectedToHold);
        addedClaimValues.Contains(Permissions.EditOilPatterns.Value).ShouldBe(expectedToHold);
        addedClaimValues.Contains(Permissions.DeleteOilPatterns.Value).ShouldBe(expectedToHold);
        addedClaimValues.Contains(Permissions.SetLanePattern.Value).ShouldBe(expectedToHold);
        addedClaimValues.Contains(Permissions.SetSideCuts.Value).ShouldBe(expectedToHold);
        addedClaimValues.Contains(Permissions.ViewRegistrations.Value).ShouldBe(expectedToHold);
        addedClaimValues.Contains(Permissions.ViewScores.Value).ShouldBe(expectedToHold);
    }

    [Fact(DisplayName = "SeedAsync should log and throw instead of continuing when role creation fails")]
    public async Task SeedAsync_ShouldLogAndThrow_WhenRoleCreationFails()
    {
        // Arrange
        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.Admin);

        var identityError = new IdentityError { Code = "DuplicateRoleName", Description = "Role name 'Admin' is already taken." };

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.Admin))
            .ReturnsAsync((ApplicationRole?)null);
        roleManagerMock
            .Setup(m => m.CreateAsync(It.Is<ApplicationRole>(r => r.Name == Roles.Admin)))
            .ReturnsAsync(IdentityResult.Failed(identityError));

        var logger = new FakeLogger();

        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, logger));

        // Assert
        exception.Message.ShouldContain("DuplicateRoleName");
        exception.Message.ShouldContain(Roles.Admin);

        var logRecord = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        logRecord.Level.ShouldBe(LogLevel.Critical);
        logRecord.Message.ShouldContain(Roles.Admin);
        logRecord.Message.ShouldContain("DuplicateRoleName");
    }

    [Fact(DisplayName = "SeedAsync should log and throw instead of continuing when adding a permission claim fails")]
    public async Task SeedAsync_ShouldLogAndThrow_WhenAddClaimFails()
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: Roles.TournamentDirector);
        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, Roles.TournamentDirector);

        var identityError = new IdentityError { Code = "ConcurrencyFailure", Description = "Optimistic concurrency failure." };

        roleManagerMock
            .Setup(m => m.FindByNameAsync(Roles.TournamentDirector))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(
                existingRole,
                It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType && c.Value == Permissions.CreateTournament.Value)))
            .ReturnsAsync(IdentityResult.Failed(identityError));

        var logger = new FakeLogger();

        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, logger));

        // Assert
        exception.Message.ShouldContain("ConcurrencyFailure");

        var logRecord = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        logRecord.Level.ShouldBe(LogLevel.Critical);
        logRecord.Message.ShouldContain(Roles.TournamentDirector);
    }

    [Theory(DisplayName = "SeedAsync should add the TriggerBackgroundJobs claim only to Admin and Webmaster")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
    [InlineData(Roles.Manager, false, TestDisplayName = "Manager does not hold it")]
    [InlineData(Roles.TournamentDirector, false, TestDisplayName = "Tournament Director does not hold it")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
    public async Task SeedAsync_ShouldAddTriggerBackgroundJobsClaimOnlyToAdminAndWebmaster(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        addedClaimValues.Contains(Permissions.TriggerBackgroundJobs.Value).ShouldBe(expectedToHold);
    }

    [Theory(DisplayName = "SeedAsync should add the ViewBackgroundJobsDashboard claim to Admin, Webmaster, Manager and Tournament Director only")]
    [InlineData(Roles.Admin, true, TestDisplayName = "Admin holds it")]
    [InlineData(Roles.Webmaster, true, TestDisplayName = "Webmaster holds it")]
    [InlineData(Roles.Manager, true, TestDisplayName = "Manager holds it")]
    [InlineData(Roles.TournamentDirector, true, TestDisplayName = "Tournament Director holds it")]
    [InlineData(Roles.Journalist, false, TestDisplayName = "Journalist does not hold it")]
    [InlineData(Roles.Member, false, TestDisplayName = "Member does not hold it")]
    public async Task SeedAsync_ShouldAddViewBackgroundJobsDashboardClaimToStaffRolesOnly(string roleName, bool expectedToHold)
    {
        // Arrange
        var existingRole = ApplicationRoleFactory.Create(name: roleName);
        var addedClaimValues = new List<string>();

        var roleManagerMock = CreateRoleManagerMock();
        SetupOtherRolesAlreadySynced(roleManagerMock, roleName);

        roleManagerMock
            .Setup(m => m.FindByNameAsync(roleName))
            .ReturnsAsync(existingRole);
        roleManagerMock
            .Setup(m => m.GetClaimsAsync(existingRole))
            .ReturnsAsync([]);
        roleManagerMock
            .Setup(m => m.AddClaimAsync(existingRole, It.Is<Claim>(c => c.Type == SecurityRoleSeeder.PermissionClaimType)))
            .Callback<ApplicationRole, Claim>((_, claim) => addedClaimValues.Add(claim.Value))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        await SecurityRoleSeeder.SeedAsync(roleManagerMock.Object, NullLogger.Instance);

        // Assert
        addedClaimValues.Contains(Permissions.ViewBackgroundJobsDashboard.Value).ShouldBe(expectedToHold);
    }
}