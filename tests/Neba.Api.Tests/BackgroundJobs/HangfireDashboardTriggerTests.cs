using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;

using Hangfire;
using Hangfire.Common;
using Hangfire.Dashboard;
using Hangfire.InMemory;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Neba.Api.BackgroundJobs;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.BackgroundJobs;

// Runs the production UseBackgroundJobsDashboard, so the real IsReadOnlyFunc is under test.
// Hangfire 1.8.25's CommandDispatcher/BatchCommandDispatcher return 401 when IsReadOnly (decompiled).
[IntegrationTest]
[Component("Infrastructure.BackgroundJobs")]
public sealed class HangfireDashboardTriggerTests : IAsyncLifetime
{
    private const string RecurringJobId = "dashboard-trigger-test";
    private const string UserId = "01JX0000000000000000000777";

    private static readonly Uri TriggerUri = new("/background-jobs/recurring/trigger", UriKind.Relative);

    private readonly InMemoryStorage _storage = new();
#pragma warning disable CA2213 // Stopped, never disposed (docs/learnings/testing.md)
    private WebApplication _app = null!;
#pragma warning restore CA2213

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddHttpContextAccessor();
        builder.Services
            .AddAuthentication(HeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(HeaderAuthenticationHandler.SchemeName, null);

        // What AddHangfire registers, without AddHangfire: its IGlobalConfiguration factory sets Hangfire's static
        // LogProvider and JobActivator.Current when first resolved (docs/learnings/testing.md). Reading
        // GlobalConfiguration.Configuration changes nothing.
        builder.Services.AddSingleton<IGlobalConfiguration>(GlobalConfiguration.Configuration);
        builder.Services.AddSingleton<JobStorage>(_storage);
        builder.Services.AddSingleton(DashboardRoutes.Routes);
        // Its own filter list, not the global one, with the production client filter in it.
        builder.Services.AddSingleton<IRecurringJobManager>(services => new RecurringJobManager(
            _storage,
            new JobFilterCollection { new DashboardTriggerActorFilter(services.GetRequiredService<IHttpContextAccessor>()) }));

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseBackgroundJobsDashboard();
        await _app.StartAsync(TestContext.Current.CancellationToken);

        new RecurringJobManager(_storage, new JobFilterCollection())
            .AddOrUpdate(RecurringJobId, Job.FromExpression(() => Console.WriteLine("noop")), Cron.Never());
    }

    public async ValueTask DisposeAsync()
    {
        // Stopped, never disposed (docs/learnings/testing.md).
        await _app.StopAsync(TestContext.Current.CancellationToken);
        _storage.Dispose();
    }

    private HttpClient CreateClient(params Permissions[] permissions)
    {
        var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add(HeaderAuthenticationHandler.UserHeader, UserId);
        client.DefaultRequestHeaders.Add(HeaderAuthenticationHandler.PermissionsHeader, string.Join(",", permissions.Select(p => p.Value)));
        return client;
    }

    private static FormUrlEncodedContent TriggerForm()
        => new([new KeyValuePair<string, string>("jobs[]", RecurringJobId)]);

    [Fact(DisplayName = "A dashboard viewer without TriggerBackgroundJobs should be refused when triggering a recurring job, and nothing should be queued")]
    public async Task TriggerRecurringJob_ShouldReturn401AndQueueNothing_WhenViewerCannotTrigger()
    {
        // Arrange
        using var client = CreateClient(Permissions.ViewBackgroundJobsDashboard);
        using var form = TriggerForm();

        // Act
        using var response = await client.PostAsync(TriggerUri, form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        _storage.GetMonitoringApi().EnqueuedCount("default").ShouldBe(0);
    }

    [Fact(DisplayName = "A dashboard user with TriggerBackgroundJobs should queue the job, stamped with who triggered it")]
    public async Task TriggerRecurringJob_ShouldQueueStampedJob_WhenUserCanTrigger()
    {
        // Arrange
        using var client = CreateClient(Permissions.ViewBackgroundJobsDashboard, Permissions.TriggerBackgroundJobs);
        using var form = TriggerForm();

        // Act
        using var response = await client.PostAsync(TriggerUri, form, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var jobId = _storage.GetMonitoringApi().EnqueuedJobs("default", 0, 10).ShouldHaveSingleItem().Key;
        using var connection = _storage.GetConnection();
        connection.GetJobParameter(jobId, "TriggeredBy").ShouldBe($"\"{UserId}\"");
    }

    internal sealed class HeaderAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "TestHeader";
        public const string UserHeader = "X-Test-User";
        public const string PermissionsHeader = "X-Test-Permissions";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(UserHeader, out var user))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            Claim[] claims =
            [
                new(ClaimTypes.NameIdentifier, user.ToString()),
                .. Request.Headers[PermissionsHeader].ToString()
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(permission => new Claim(Permissions.ClaimType, permission))
            ];
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));

            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
        }
    }
}
