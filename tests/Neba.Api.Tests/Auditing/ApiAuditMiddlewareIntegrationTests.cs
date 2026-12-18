using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Json;

using Audit.Core;
using Audit.Core.Providers;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Neba.Api.Auditing;
using Neba.Api.Contracts.Compliance;
using Neba.Api.Discord;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Auditing;

[IntegrationTest]
[Component("Auditing")]
[Collection("AuditConfigurationSequential")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
public sealed class ApiAuditMiddlewareIntegrationTests : IAsyncLifetime
{
    private WebApplication _app = null!;

    public async ValueTask InitializeAsync()
    {
        Provider = new InMemoryDataProvider();

        Configuration.Setup()
            .Use(Provider)
            .WithCreationPolicy(EventCreationPolicy.InsertOnStartReplaceOnEnd);
        Configuration.ResetCustomActions();

        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<AuditEnrichmentAction>();
        builder.Services.AddSingleton<ApiAuditPayloadScrubbingAction>();
        // UseApiAuditMiddleware() resolves IDiscordNotifier to wrap the audit data provider in a
        // ResilientAuditDataProvider - this test's minimal container has no real Discord wiring
        // (AddDiscord() isn't called here), so a strict stub with no setups stands in. Never invoked
        // by these tests: none of them drive an audit storage failure.
        builder.Services.AddSingleton(new Mock<IDiscordNotifier>(MockBehavior.Strict).Object);
        builder.Services.AddFastEndpoints(o => o.Filter = type => type.DeclaringType == typeof(ApiAuditMiddlewareIntegrationTests));

        _app = builder.Build();

        // UseApiAuditMiddleware() itself resolves AuditEnrichmentAction/ApiAuditPayloadScrubbingAction
        // from app.Services and registers them as custom actions, and wraps Configuration.DataProvider
        // in a ResilientAuditDataProvider - so _provider (captured above) is what GetAllEvents() reads.
        _app.UseApiAuditMiddleware();

        // UseFastEndpoints() overwrites the process-wide static ValidatorOptions.Global.PropertyNameResolver
        // (to apply the app's JSON naming policy to FluentValidation error PropertyNames) whenever
        // Config.Validation.UsePropertyNamingPolicy is true and a PropertyNamingPolicy is configured - both true
        // by default. Since MTP runs the whole test assembly in one shared process, that mutation leaks into
        // every other validator's bare .Validate() call for the rest of the run - including tests running
        // concurrently in other collections - converting PascalCase PropertyName assertions (e.g. "SeasonId")
        // to camelCase and breaking unrelated validator tests. This test doesn't exercise FluentValidation
        // naming at all, so disable the option here rather than merely restoring it afterward.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync(TestContext.Current.CancellationToken);

        // Deliberately not disposing _app: UseFastEndpoints() points FastEndpoints' process-wide
        // static service resolver at this host's IServiceProvider. Disposing it here would leave
        // that global resolver pointing at a disposed provider for the rest of the test run,
        // breaking every unrelated Factory.Create<TEndpoint>() call (unit tests in other classes)
        // that happens to execute concurrently afterward with an ObjectDisposedException. The host
        // is in-memory (TestServer) and short-lived for the process, so leaking it is an acceptable
        // trade-off versus corrupting shared FastEndpoints test infrastructure.
        Configuration.ResetCustomActions();
    }

    private InMemoryDataProvider Provider { get; set; } = null!;

    [Fact(DisplayName = "A GET request does not produce an audit event")]
    public async Task Get_ShouldNotProduceAuditEvent()
    {
        // Arrange
        using var client = _app.GetTestClient();

        // Act
        var response = await client.GetAsync(new Uri("/widgets/abc", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        Provider.GetAllEvents().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A request to an excluded path does not produce an audit event")]
    public async Task Post_ShouldNotProduceAuditEvent_WhenPathIsExcluded()
    {
        // Arrange
        using var client = _app.GetTestClient();

        // Act
        var response = await client.PostAsync(new Uri("/debug/ping", UriKind.Relative), content: null, TestContext.Current.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        Provider.GetAllEvents().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A command endpoint produces an audit event with a scrubbed request and response body")]
    public async Task Post_ShouldProduceAuditEvent_WithScrubbedRequestAndResponseBody()
    {
        // Arrange
        using var client = _app.GetTestClient();
        using var payload = JsonContent.Create(new
        {
            name = "Pat",
            email = "pat@example.com",
            secret = "hunter2"
        });

        // Act
        var response = await client.PostAsync(new Uri("/widgets", UriKind.Relative), payload, TestContext.Current.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();

        var auditEvent = Provider.GetAllEvents().ShouldHaveSingleItem().ShouldBeOfType<Audit.WebApi.AuditEventWebApi>();
        auditEvent.EventType.ShouldBe("Api:POST:/widgets");
        auditEvent.CustomFields["ActorId"].ShouldBe("anonymous");
        auditEvent.CustomFields.ShouldContainKey("CorrelationId");

        var requestBody = auditEvent.Action.RequestBody!.Value
            .ShouldBeAssignableTo<IReadOnlyDictionary<string, object?>>()!;

        requestBody.ShouldNotContainKey(nameof(CreateWidgetRequest.Secret));
        requestBody[nameof(CreateWidgetRequest.Email)].ShouldBe("p" + new string('*', "pat@example.com".Length - 1));
        requestBody[nameof(CreateWidgetRequest.Name)].ShouldBe("Pat");

        var responseBody = auditEvent.Action.ResponseBody!.Value
            .ShouldBeAssignableTo<IReadOnlyDictionary<string, object?>>()!;

        responseBody[nameof(CreateWidgetResponse.Id)].ShouldBe("widget-1");
    }

    [Fact(DisplayName = "A request with a required private value keeps its audit body and never stores the value")]
    public async Task Post_ShouldKeepRequestBody_WhenRequiredValueIsPrivate()
    {
        // Arrange
        using var client = _app.GetTestClient();
        using var payload = JsonContent.Create(new { email = "pat@example.com", password = "hunter2" });

        // Act
        var response = await client.PostAsync(new Uri("/sign-ins", UriKind.Relative), payload, TestContext.Current.CancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var auditEvent = Provider.GetAllEvents().ShouldHaveSingleItem().ShouldBeOfType<Audit.WebApi.AuditEventWebApi>();
        var requestBody = auditEvent.Action.RequestBody!.Value.ShouldBeAssignableTo<IReadOnlyDictionary<string, object?>>()!;
        requestBody.Keys.ShouldBe([nameof(SignInRequest.Email)]);
    }

    public sealed class SignInRequest
    {
        [PersonalData]
        public required string Email { get; init; }

        [PrivateData]
        public required string Password { get; init; }
    }

    public sealed class SignInEndpoint : Endpoint<SignInRequest>
    {
        public override void Configure()
        {
            Post("/sign-ins");
            AllowAnonymous();
        }

        public override async Task HandleAsync(SignInRequest req, CancellationToken ct)
            => await Send.OkAsync(cancellation: ct);
    }

    public sealed class CreateWidgetRequest
    {
        public string Name { get; init; } = string.Empty;

        [PersonalData]
        public string Email { get; init; } = string.Empty;

        [PrivateData]
        public string Secret { get; init; } = string.Empty;
    }

    public sealed class CreateWidgetResponse
    {
        public string Id { get; init; } = string.Empty;
    }

    public sealed class CreateWidgetEndpoint : Endpoint<CreateWidgetRequest, CreateWidgetResponse>
    {
        public override void Configure()
        {
            Post("/widgets");
            AllowAnonymous();
        }

        public override async Task HandleAsync(CreateWidgetRequest req, CancellationToken ct)
            => await Send.OkAsync(new CreateWidgetResponse { Id = "widget-1" }, ct);
    }

    public sealed class GetWidgetEndpoint : EndpointWithoutRequest<CreateWidgetResponse>
    {
        public override void Configure()
        {
            Get("/widgets/{id}");
            AllowAnonymous();
        }

        public override async Task HandleAsync(CancellationToken ct)
            => await Send.OkAsync(new CreateWidgetResponse { Id = Route<string>("id") ?? string.Empty }, ct);
    }

    public sealed class DebugPingEndpoint : EndpointWithoutRequest
    {
        public override void Configure()
        {
            Post("/debug/ping");
            AllowAnonymous();
        }

        public override async Task HandleAsync(CancellationToken ct)
            => await Send.OkAsync(cancellation: ct);
    }
}