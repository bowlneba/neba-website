using System.Security.Claims;

using Hangfire.Client;
using Hangfire.Common;
using Hangfire.InMemory;
using Hangfire.Server;
using Hangfire.States;
using Hangfire.Storage;

using Microsoft.AspNetCore.Http;

using Neba.Api.BackgroundJobs;
using Neba.Api.Identity;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.BackgroundJobs;

[UnitTest]
[Component("Infrastructure.BackgroundJobs")]
public sealed class DashboardTriggerActorFilterTests
{
    private const string UserId = "01JX0000000000000000000777";

    // Under app.Map("/background-jobs"), the dashboard sees PathBase "/background-jobs" and Path "/recurring/trigger".
    private static HttpContext Request(string pathBase, string path, bool signedIn)
    {
        var context = new DefaultHttpContext();
        context.Request.PathBase = pathBase;
        context.Request.Path = path;
        context.User = signedIn
            ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, UserId)], "TestAuth"))
            : new ClaimsPrincipal(new ClaimsIdentity());

        return context;
    }

    [Fact(DisplayName = "OnCreating should stamp TriggeredBy with the user id for a job created by a signed-in dashboard request")]
    public void OnCreating_ShouldStampTriggeredBy_WhenDashboardRequestIsSignedIn()
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor { HttpContext = Request("/background-jobs", "/recurring/trigger", signedIn: true) });
        using var scope = new TestCreatingContextScope();

        // Act
        filter.OnCreating(scope.Context);

        // Assert
        scope.Context.GetJobParameter<string>("TriggeredBy").ShouldBe(UserId);
    }

    [Fact(DisplayName = "OnCreating should not stamp TriggeredBy for a dashboard request that is not signed in")]
    public void OnCreating_ShouldNotStamp_WhenDashboardRequestIsAnonymous()
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor { HttpContext = Request("/background-jobs", "/recurring/trigger", signedIn: false) });
        using var scope = new TestCreatingContextScope();

        // Act
        filter.OnCreating(scope.Context);

        // Assert
        scope.Context.GetJobParameter<string>("TriggeredBy").ShouldBeNull();
    }

    [Theory(DisplayName = "OnCreating should not stamp TriggeredBy for a signed-in request outside the dashboard")]
    [InlineData("", "/legacy/bowlers/new", TestDisplayName = "A legacy endpoint")]
    [InlineData("", "/background-jobs-report", TestDisplayName = "A path that only starts with the same letters")]
    [InlineData("", "/users/reset-password", TestDisplayName = "An API endpoint that queues a job")]
    public void OnCreating_ShouldNotStamp_WhenRequestIsOutsideTheDashboard(string pathBase, string path)
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor { HttpContext = Request(pathBase, path, signedIn: true) });
        using var scope = new TestCreatingContextScope();

        // Act
        filter.OnCreating(scope.Context);

        // Assert
        scope.Context.GetJobParameter<string>("TriggeredBy").ShouldBeNull();
    }

    [Fact(DisplayName = "OnCreating should not stamp TriggeredBy for a job created with no request, such as by another job")]
    public void OnCreating_ShouldNotStamp_WhenThereIsNoRequest()
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor { HttpContext = null });
        using var scope = new TestCreatingContextScope();

        // Act
        filter.OnCreating(scope.Context);

        // Assert
        scope.Context.GetJobParameter<string>("TriggeredBy").ShouldBeNull();
    }

    [Fact(DisplayName = "OnPerforming should make the TriggeredBy user the audit actor, and OnPerformed should restore the previous actor")]
    public void OnPerforming_ShouldSetActor_AndOnPerformedShouldRestoreIt()
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor());
        using var scope = new TestPerformContextScope();
        scope.Context.Connection.SetJobParameter(scope.Context.BackgroundJob.Id, "TriggeredBy", $"\"{UserId}\"");

        // Act
        filter.OnPerforming(new PerformingContext(scope.Context));
        var actorDuringJob = AmbientActorContext.ActorId;
        filter.OnPerformed(new PerformedContext(scope.Context, null, canceled: false, null));

        // Assert
        actorDuringJob.ShouldBe(UserId);
        AmbientActorContext.ActorId.ShouldBeNull();
    }

    [Fact(DisplayName = "OnPerforming should leave the actor alone when the job has no TriggeredBy parameter")]
    public void OnPerforming_ShouldNotSetActor_WhenParameterIsMissing()
    {
        // Arrange
        var filter = new DashboardTriggerActorFilter(new HttpContextAccessor());
        using var scope = new TestPerformContextScope();
        using var actor = AmbientActorContext.SetActor("existing-actor");

        // Act
        filter.OnPerforming(new PerformingContext(scope.Context));
        var actorDuringJob = AmbientActorContext.ActorId;
        filter.OnPerformed(new PerformedContext(scope.Context, null, canceled: false, null));

        // Assert
        actorDuringJob.ShouldBe("existing-actor");
        AmbientActorContext.ActorId.ShouldBe("existing-actor");
    }

    // Same shape as CorrelationIdJobFilterTests' private helper.
    private sealed class TestCreatingContextScope : IDisposable
    {
        private readonly InMemoryStorage _storage = new();
        private readonly IStorageConnection _connection;

        public TestCreatingContextScope()
        {
            _connection = _storage.GetConnection();
            Context = new CreatingContext(new CreateContext(
                _storage, _connection, Job.FromExpression(() => Console.WriteLine("noop")), new EnqueuedState()));
        }

        public CreatingContext Context { get; }

        public void Dispose()
        {
            _connection.Dispose();
            _storage.Dispose();
        }
    }
}
