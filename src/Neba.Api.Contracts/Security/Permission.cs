using System.Diagnostics.CodeAnalysis;

using Ardalis.SmartEnum;

namespace Neba.Api.Contracts.Security;

/// <summary>
/// Represents a permission in the system.
/// </summary>
[SuppressMessage("Naming", "CA1724:Type names should not match namespaces",
    Justification = "Permissions is the established domain term for this concept; System.Security.Permissions is not referenced anywhere in this codebase.")]
public sealed class Permissions
    : SmartEnum<Permissions, string>
{
    /// <summary>
    /// The claim type used to carry a permission value on a <see cref="System.Security.Claims.ClaimsPrincipal"/>
    /// (JWT claim, role claim, and cookie identity claim all agree on this single constant).
    /// </summary>
    public const string ClaimType = "permission";

    /// <summary>
    /// The claim type that removes a permission from a single user even when one of their roles grants it.
    /// Stored on the user (AspNetUserClaims), never on a role or in a JWT. A caller reads its own denials from the
    /// current-user endpoint; the API reads them from the store when a rule depends on a denial.
    /// </summary>
    public const string DeniedClaimType = "permission.denied";

    #region System

    /// <summary>
    /// Permission to create a new user in the system.
    /// </summary>
    public static readonly Permissions CreateUser = new("System.CreateUser", "Create User");

    /// <summary>
    /// Permission to edit a user account (currently: that user's permission overrides).
    /// </summary>
    public static readonly Permissions EditUser = new("System.EditUser", "Edit User");

    /// <summary>
    /// Permission to reset a user's password in the system.
    /// </summary>
    public static readonly Permissions ResetUserPassword = new("System.ResetUserPassword", "Reset User Password");

    /// <summary>
    /// Permission to list user accounts in the system.
    /// </summary>
    public static readonly Permissions GetUsers = new("System.GetUsers", "Get Users");

    #endregion

    #region News

    /// <summary>
    /// Permission to create a news article.
    /// </summary>
    public static readonly Permissions CreateArticle = new("News.CreateArticle", "Create Article");

    /// <summary>
    /// Permission to edit a news article.
    /// </summary>
    public static readonly Permissions EditArticle = new("News.EditArticle", "Edit Article");

    /// <summary>
    /// Permission to delete a news article.
    /// </summary>
    public static readonly Permissions DeleteArticle = new("News.DeleteArticle", "Delete Article");

    /// <summary>
    /// A collection of permissions related to article management.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> ArticleManagementPermissions =
    [
        CreateArticle,
        EditArticle,
        DeleteArticle,
    ];

    /// <summary>
    /// Policy name satisfied when the caller holds any permission in <see cref="ArticleManagementPermissions"/>.
    /// </summary>
    public const string CanManageArticlesPolicyName = "CanManageArticles";

    #endregion

    #region Sponsors

    /// <summary>
    /// Permission to create a sponsor.
    /// </summary>
    public static readonly Permissions CreateSponsor = new("Sponsors.CreateSponsor", "Create Sponsor");

    /// <summary>
    /// Permission to edit a sponsor.
    /// </summary>
    public static readonly Permissions EditSponsor = new("Sponsors.EditSponsor", "Edit Sponsor");

    /// <summary>
    /// A collection of permissions related to sponsor management.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> SponsorManagementPermissions =
    [
        CreateSponsor,
        EditSponsor,
    ];

    /// <summary>
    /// Policy name satisfied when the caller holds any permission in <see cref="SponsorManagementPermissions"/>.
    /// </summary>
    public const string CanManageSponsorsPolicyName = "CanManageSponsors";

    #endregion

    #region Hall of Fame

    /// <summary>
    /// Permission to upload, replace, or remove a Hall of Fame inductee's photo and set its focal point.
    /// </summary>
    public static readonly Permissions EditHallOfFamePhoto = new("HallOfFame.EditHallOfFamePhoto", "Edit Hall of Fame Photo");

    #endregion

    #region Tournaments

    /// <summary>
    /// Permission to create a tournament.
    /// </summary>
    public static readonly Permissions CreateTournament = new("Tournaments.CreateTournament", "Create Tournament");

    /// <summary>
    /// Permission to add or remove sponsors on a tournament.
    /// </summary>
    public static readonly Permissions ManageTournamentSponsors = new("Tournaments.ManageSponsors", "Manage Tournament Sponsors");

    /// <summary>
    /// Permission to edit an existing tournament.
    /// </summary>
    public static readonly Permissions EditTournament = new("Tournaments.EditTournament", "Edit Tournament");

    /// <summary>
    /// Permission to replace or remove a tournament's logo without being able to edit the rest of the tournament.
    /// </summary>
    public static readonly Permissions EditTournamentLogo = new("Tournaments.EditTournamentLogo", "Edit Tournament Logo");

    /// <summary>
    /// Permission to delete an existing tournament.
    /// </summary>
    public static readonly Permissions DeleteTournament = new("Tournaments.DeleteTournament", "Delete Tournament");

    /// <summary>
    /// Permission to mark a tournament truncated or cancelled.
    /// </summary>
    public static readonly Permissions ManageTournamentStatus = new("Tournaments.ManageTournamentStatus", "Manage Tournament Status");

    /// <summary>
    /// Permission to set or remove a tournament's lane pattern, and to see it before its reveal. Held by Admin,
    /// Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions SetLanePattern = new("Tournaments.SetLanePattern", "Set Lane Pattern");

    /// <summary>
    /// Permission to see and change a tournament's side cuts. Held by Admin, Webmaster, Manager and Tournament
    /// Director.
    /// </summary>
    public static readonly Permissions SetSideCuts = new("Tournaments.SetSideCuts", "Set Side Cuts");

    /// <summary>
    /// Permission to see a tournament's artifacts, including staff-only files. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewTournamentArtifacts = new("Tournaments.ViewArtifacts", "View Tournament Artifacts");

    /// <summary>
    /// Permission to add a file to a tournament. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions UploadTournamentArtifacts = new("Tournaments.UploadArtifacts", "Upload Tournament Artifacts");

    /// <summary>
    /// Permission to change a tournament artifact's name, category, audience or squad. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions EditTournamentArtifacts = new("Tournaments.EditArtifacts", "Edit Tournament Artifacts");

    /// <summary>
    /// Permission to remove a tournament artifact and its file. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions DeleteTournamentArtifacts = new("Tournaments.DeleteArtifacts", "Delete Tournament Artifacts");

    /// <summary>
    /// A collection of permissions related to tournament management.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> TournamentManagementPermissions =
    [
        CreateTournament,
        ManageTournamentSponsors,
        EditTournament,
        DeleteTournament,
        ManageTournamentStatus
    ];

    /// <summary>
    /// Policy name satisfied when the caller holds any permission in <see cref="TournamentManagementPermissions"/>.
    /// </summary>
    public const string CanManageTournamentsPolicyName = "CanManageTournaments";

    /// <summary>
    /// Permissions that let a caller upload a tournament logo to staging.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> TournamentLogoUploadPermissions =
    [
        CreateTournament,
        EditTournament,
        EditTournamentLogo
    ];

    /// <summary>
    /// Policy name satisfied when the caller holds any permission in <see cref="TournamentLogoUploadPermissions"/>.
    /// </summary>
    public const string CanUploadTournamentLogoPolicyName = "CanUploadTournamentLogo";

    #endregion

    #region Series

    /// <summary>
    /// Permission to create a Series.
    /// </summary>
    public static readonly Permissions CreateSeries = new("Series.CreateSeries", "Create Series");

    /// <summary>
    /// Permission to edit a Series' name and Stages. Does not cover payouts.
    /// </summary>
    public static readonly Permissions EditSeries = new("Series.EditSeries", "Edit Series");

    /// <summary>
    /// Permission to delete an unlocked Series.
    /// </summary>
    public static readonly Permissions DeleteSeries = new("Series.DeleteSeries", "Delete Series");

    /// <summary>
    /// Permission to replace or remove a Series' logo without being able to edit the rest of the Series.
    /// </summary>
    public static readonly Permissions EditSeriesLogo = new("Series.EditSeriesLogo", "Edit Series Logo");

    /// <summary>
    /// Permission to add a bowler to a Qualifying Stage, clear a slot, or remove such an override. Held by Admin and Webmaster.
    /// </summary>
    public static readonly Permissions ManageAdvancement = new("Series.ManageAdvancement", "Manage Series Advancement");

    /// <summary>
    /// Permission to mark a reviewed Series Stage Official. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions MakeStageOfficial = new("Series.MakeStageOfficial", "Make Series Tournament Official");

    /// <summary>
    /// Permission to set a Series' prize fund, override and correct payouts, and view saved payouts. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions ManagePayouts = new("Series.ManagePayouts", "Manage Series Payouts");

    /// <summary>
    /// Permission to replace a finalist and enter the Finale order. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ManageFinale = new("Series.ManageFinale", "Manage Series Finale");

    /// <summary>
    /// Permissions that let a caller read a Series' advancement: the editors, those who mark Stages Official
    /// and those who run the Finale.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> SeriesAdvancementViewPermissions =
    [
        EditSeries,
        MakeStageOfficial,
        ManageFinale
    ];

    /// <summary>
    /// Policy name satisfied when the caller holds any permission in <see cref="SeriesAdvancementViewPermissions"/>.
    /// </summary>
    public const string CanViewSeriesAdvancementPolicyName = "CanViewSeriesAdvancement";

    /// <summary>
    /// Permissions that let a caller upload a Series logo to staging.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> SeriesLogoUploadPermissions =
    [
        CreateSeries,
        EditSeries,
        EditSeriesLogo
    ];

    /// <summary>
    /// Policy name satisfied when the caller holds any permission in <see cref="SeriesLogoUploadPermissions"/>.
    /// </summary>
    public const string CanUploadSeriesLogoPolicyName = "CanUploadSeriesLogo";

    #endregion

    #region Documents

    /// <summary>
    /// Permission to force-refresh a single document's cached copy from Google Drive.
    /// </summary>
    public static readonly Permissions RefreshDocument = new("Documents.RefreshDocument", "Refresh Document");

    #endregion

    #region Background Jobs

    /// <summary>
    /// Permission to view the background jobs dashboard. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewBackgroundJobsDashboard = new("BackgroundJobs.ViewDashboard", "View Background Jobs Dashboard");

    /// <summary>
    /// Permission to trigger, requeue and delete jobs on the background jobs dashboard. Opening the dashboard still
    /// needs <see cref="ViewBackgroundJobsDashboard"/>. Held by Admin and Webmaster.
    /// </summary>
    public static readonly Permissions TriggerBackgroundJobs = new("BackgroundJobs.TriggerJobs", "Trigger Background Jobs");

    #endregion

    #region Tax

    /// <summary>
    /// Permission to view yearly 1099 earnings and whether a tax year is ready to file. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions ViewTaxReadiness = new("Tax.ViewReadiness", "View Tax Readiness");

    /// <summary>
    /// Permission to check, manually verify, rename and return bowlers for TIN matching. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions VerifyTin = new("Tax.VerifyTin", "Verify TINs");

    /// <summary>
    /// Permission to prepare, send, discard, mail and mark 1099 returns. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions FileTaxReturns = new("Tax.File", "File Tax Returns");

    /// <summary>
    /// Permission to enter and change pay for work and to mark a tax year's pay complete. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions EnterTaxPay = new("Tax.EnterPay", "Enter Tax Pay");

    #endregion

    #region Memberships

    /// <summary>
    /// Permission to view the membership dashboard. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions ViewMemberships = new("Memberships.View", "View Memberships");

    #endregion

    #region Oil Patterns

    /// <summary>
    /// Permission to view the oil pattern library. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewOilPatterns = new("OilPatterns.View", "View Oil Patterns");

    /// <summary>
    /// Permission to add an oil pattern. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions CreateOilPatterns = new("OilPatterns.Create", "Create Oil Patterns");

    /// <summary>
    /// Permission to edit an oil pattern. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions EditOilPatterns = new("OilPatterns.Edit", "Edit Oil Patterns");

    /// <summary>
    /// Permission to delete an unused oil pattern. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions DeleteOilPatterns = new("OilPatterns.Delete", "Delete Oil Patterns");

    #endregion

    #region Fines

    /// <summary>
    /// Permission to add to the list of fines. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions CreateFineTemplates = new("FineTemplates.Create", "Add to the List of Fines");

    /// <summary>
    /// Permission to change, retire or bring back an entry in the list of fines. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions EditFineTemplates = new("FineTemplates.Edit", "Edit the List of Fines");

    /// <summary>
    /// Permission to delete a fine never given from the list of fines. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions DeleteFineTemplates = new("FineTemplates.Delete", "Delete from the List of Fines");

    /// <summary>
    /// Permission to see bowler fines and the list of fines. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewFines = new("Fines.View", "View Fines");

    /// <summary>
    /// Permission to give a bowler a fine. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions GiveFines = new("Fines.Give", "Give Fines");

    /// <summary>
    /// Permission to change an unpaid bowler fine. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions EditFines = new("Fines.Edit", "Edit Fines");

    /// <summary>
    /// Permission to delete an unpaid bowler fine entered by mistake. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions DeleteFines = new("Fines.Delete", "Delete Fines");

    /// <summary>
    /// Permission to waive an unpaid bowler fine. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions WaiveFines = new("Fines.Waive", "Waive Fines");

    /// <summary>
    /// Permission to mark a fine paid or undo it. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions RecordFinePayments = new("Fines.RecordPayment", "Record Fine Payments");

    #endregion

    #region Cache

    /// <summary>
    /// Permission to clear the application's L1/L2 cache.
    /// </summary>
    public static readonly Permissions ClearCache = new("Cache.Clear", "Clear Cache");

    #endregion

    /// <summary>
    /// Permission to see bowler addresses and their counts. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewBowlerAddresses = new("Bowlers.ViewAddresses", "View Bowler Addresses");

    /// <summary>
    /// Permission to look up and save a bowler's address, and to send one to the management software again.
    /// Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions VerifyBowlerAddresses = new("Bowlers.VerifyAddresses", "Verify Bowler Addresses");

    /// <summary>
    /// Permission to see the staff bowling center pages. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewBowlingCenters = new("BowlingCenters.ViewCenters", "View Bowling Center Records");

    /// <summary>
    /// Permission to check and save a bowling center's address. Held by Admin, Webmaster and Manager.
    /// </summary>
    public static readonly Permissions VerifyBowlingCenterAddress = new("BowlingCenters.VerifyAddress", "Verify Bowling Center Address");

    /// <summary>
    /// Permission to change a bowling center's lanes. Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions EditBowlingCenterLanes = new("BowlingCenters.EditLanes", "Edit Bowling Center Lanes");

    /// <summary>
    /// Permission to see a tournament's registrations: who is in each squad, their lanes, and who has not paid.
    /// Held by Admin, Webmaster, Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions ViewRegistrations = new("Registrations.View", "View Registrations");

    /// <summary>
    /// Permission to see and print squad scores in the Tournament Portal. Held by Admin, Webmaster, Manager and
    /// Tournament Director.
    /// </summary>
    public static readonly Permissions ViewScores = new("Scores.View", "View Scores");

    /// <summary>
    /// Permission to print a tournament's finals reports and save public copies of them. Held by Admin, Webmaster,
    /// Manager and Tournament Director.
    /// </summary>
    public static readonly Permissions PrintFinalsReports = new("Tournaments.PrintFinalsReports", "Print Finals Reports");

    /// <summary>
    /// Permission to record side prizes and SMART marks and make the prize list. Held by Admin, Webmaster, Manager and
    /// Tournament Director.
    /// </summary>
    public static readonly Permissions ManagePrizeList = new("Tournaments.ManagePrizeList", "Manage Prize List");

    /// <summary>
    /// Permission to set up side prize funds and record their winners. Held by Admin, Webmaster, Manager and
    /// Tournament Director.
    /// </summary>
    public static readonly Permissions ManageSideFunds = new("Tournaments.ManageSideFunds", "Manage Side Prize Funds");

    /// <summary>
    /// Permission to see and make a tournament's lineage statement. Held by Admin, Webmaster, Manager and Tournament
    /// Director.
    /// </summary>
    public static readonly Permissions ManageLineage = new("Tournaments.ManageLineage", "Manage Lineage");

    /// <summary>
    /// Permissions that let a caller look an address up.
    /// </summary>
    public static readonly IReadOnlyCollection<Permissions> AddressLookupPermissions =
    [
        VerifyBowlerAddresses,
        VerifyBowlingCenterAddress
    ];

    /// <summary>
    /// Policy name satisfied when the caller holds any permission in <see cref="AddressLookupPermissions"/>.
    /// </summary>
    public const string CanLookUpAddressesPolicyName = "CanLookUpAddresses";

    private Permissions(string key, string name)
        : base(name, key)
    { }

    /// <summary>
    /// Gets the name of the policy associated with this permission.
    /// This is used to create authorization policies dynamically based on permissions.
    /// The policy name is in the format "Permission:{PermissionValue}".
    /// For example, if the permission value is "Read", the policy name will be "Permission:Read".
    /// This allows for a consistent way to reference permissions in authorization checks.
    /// </summary>
    public string PolicyName
        => $"Permission:{Value}";

    /// <summary>
    /// The name of the policy that requires this permission and a session that signed in with two factors.
    /// The format is "MfaPermission:{PermissionValue}".
    /// </summary>
    public string MfaPolicyName
        => $"MfaPermission:{Value}";
}