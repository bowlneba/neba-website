using System.Net;

using Hangfire;
using Hangfire.Dashboard;
using Hangfire.InMemory;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.BackgroundJobs;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;

using HeaderAuthenticationHandler = Neba.Api.Tests.BackgroundJobs.HangfireDashboardTriggerTests.HeaderAuthenticationHandler;

namespace Neba.Api.Tests.BackgroundJobs;

// Runs the production UseBackgroundJobsDashboard over a route collection of its own, because UseJobsInsights
// adds its routes and a job filter to Hangfire's statics (docs/learnings/testing.md).
[IntegrationTest]
[Component("Infrastructure.BackgroundJobs")]
public sealed class HangfireDashboardJobsInsightsAdminTests : IAsyncLifetime
{
    private readonly InMemoryStorage _storage = new();
    private readonly RecordingDispatcher _dispatcher = new();
#pragma warning disable CA2213 // Stopped, never disposed (docs/learnings/testing.md)
    private WebApplication _app = null!;
#pragma warning restore CA2213

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services
            .AddAuthentication(HeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(HeaderAuthenticationHandler.SchemeName, null);

        // The pattern Job Insights 1.0.1 registers.
        var routes = new RouteCollection();
        routes.Add("/jobs-insights/api/admin/(?<path>.+)", _dispatcher);

        builder.Services.AddSingleton<IGlobalConfiguration>(GlobalConfiguration.Configuration);
        builder.Services.AddSingleton<JobStorage>(_storage);
        builder.Services.AddSingleton(routes);

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseBackgroundJobsDashboard();
        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        // Stopped, never disposed (docs/learnings/testing.md).
        await _app.StopAsync(TestContext.Current.CancellationToken);
        _storage.Dispose();
    }

    [Theory(DisplayName = "Job Insights admin paths should be refused, even to a user who may trigger jobs")]
    [InlineData("cleanup?days=0", TestDisplayName = "cleanup")]
    [InlineData("CLEANUP", TestDisplayName = "cleanup in capitals")]
    [InlineData("stats", TestDisplayName = "stats")]
    public async Task AdminPath_ShouldBeRefused(string path)
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add(HeaderAuthenticationHandler.UserHeader, "01JX0000000000000000000777");
        client.DefaultRequestHeaders.Add(
            HeaderAuthenticationHandler.PermissionsHeader,
            string.Join(",", Permissions.ViewBackgroundJobsDashboard.Value, Permissions.TriggerBackgroundJobs.Value));

        // Act
        using var response = await client.GetAsync(
            new Uri($"/background-jobs/jobs-insights/api/admin/{path}", UriKind.Relative),
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
        _dispatcher.Calls.ShouldBe(0);
    }

    private sealed class RecordingDispatcher : IDashboardDispatcher
    {
        public int Calls { get; private set; }

        public Task Dispatch(DashboardContext context)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }
}