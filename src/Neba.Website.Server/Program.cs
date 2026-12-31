using ApexCharts;

using Neba.Website.Server;
using Neba.Website.Server.Account;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Documents;
using Neba.Website.Server.FeatureManagement;
using Neba.Website.Server.Help;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.Users;
using Neba.Website.Server.Maps;
using Neba.Website.Server.ReferenceData;
using Neba.Website.Server.Services;
using Neba.Website.Server.Stats;
using Neba.Website.Server.Time;
using Neba.Website.Server.Tournaments;
using Neba.Website.Server.Tournaments.Detail.Lanes;
using Neba.Website.Server.Tournaments.Portal;
using Neba.Website.Server.Tournaments.Portal.Lineage;
using Neba.Website.Server.Tournaments.Portal.Reports;
using Neba.Website.Server.Tournaments.Portal.Scores;
using Neba.Website.Server.Tournaments.TeamEligibility;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder
    .AddServiceDefaults()
    .AddInfrastructure()
    .AddFeatureManagement();

builder.Services.AddApiServices(builder.Configuration);
builder.Services.AddLiveUpdates();
builder.Services.AddSingleton<ILaneAssignmentsFeed, LaneAssignmentsFeed>();
builder.Services.AddMaps(builder.Configuration);
builder.Services.AddApexCharts();
builder.Services.AddScoped<IStatsApiService, StatsApiService>();

builder.Services.AddAccountServices(builder.Configuration, builder.Environment);
builder.Services.AddManagementPortal();
builder.Services.AddTournamentPortal();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddOutputCache();

builder.Services.AddProxyHeaders();

builder.Services.AddSingleton<IStopwatchProvider, StopwatchProvider>();
builder.Services.AddScoped<Neba.Website.Server.Notifications.ToastService>();
builder.Services.AddScoped<Neba.Website.Server.Tournaments.OilPatternWarningHandoff>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITournamentApiService, TournamentApiService>();
builder.Services.AddScoped<ITeamEligibilityService, TeamEligibilityService>();
builder.Services.AddScoped<Neba.Website.Server.Series.SeriesTournamentOptionsLoader>();
builder.Services.AddScoped<IReferenceDataService, ReferenceDataService>();
builder.Services.AddScoped<IClientTimeZoneService, ClientTimeZoneService>();
builder.Services.AddSingleton<HelpDocumentService>();
builder.Services.AddScoped<IRulesSectionService, RulesSectionService>();

var app = builder.Build();

app.UseProxyHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

app.UseManagementPortalStatusPages();
app.UseTournamentPortalStatusPages();

// After the status pages, so a page shown in place of another is routed again.
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapTestAuthEndpoints();
}

app.UseAntiforgery();

app.UseOutputCache();

app.MapStaticAssets();
app.MapHelpImageEndpoints();
app.MapSessionTokenEndpoints();
app.MapOldUserAddresses();

var pages = app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Neba.Website.Client._Imports).Assembly);

app.MapManagementPortal(pages);
app.MapTournamentPortal(pages);
app.MapScoreSheet();
app.MapFinalsReport();
app.MapLineagePdf();
app.MapArtifactFile();

app.MapDefaultEndpoints();

await app.RunAsync();