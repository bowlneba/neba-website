using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Fines.CreateFineTemplate;
using Neba.Api.Features.Fines.DeleteFineTemplate;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.ListFineTemplates;
using Neba.Api.Features.Fines.UpdateFineTemplate;
using Neba.Api.Security;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

using Npgsql;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Fines;

/// <summary>Who may call each fines endpoint, through the real security pipeline.</summary>
[IntegrationTest]
[Component("Fines")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
public sealed class FineEndpointsAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string TemplateId = CreatedFineTemplateResponseFactory.ValidId;

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = TestAccessTokenFactory.Settings.Issuer,
            ["JwtSettings:Audience"] = TestAccessTokenFactory.Settings.Audience,
            ["JwtSettings:SigningKey"] = TestAccessTokenFactory.Settings.SigningKey,
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
        });

        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(fixture.ConnectionString).Build());
        AddHandlers(builder.Services);

        Type[] endpoints =
        [
            typeof(ListFineTemplatesEndpoint),
            typeof(CreateFineTemplateEndpoint),
            typeof(UpdateFineTemplateEndpoint),
            typeof(DeleteFineTemplateEndpoint)
        ];

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(ListFineTemplatesEndpoint).Assembly];
                options.Filter = endpoints.Contains;
            })
            .AddVersioning();

        builder.Services.AddFusionCache();
        builder.AddSecurity();

        _app = builder.Build();
        await _app.UseSecurityInfrastructureAsync();

        // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await _app.StartAsync();

        var address = _app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();

        // Stopped, never disposed: FastEndpoints keeps this host's provider in a process-wide resolver.
        await _app.StopAsync();
    }

    private static void AddHandlers(IServiceCollection services)
    {
        var list = new Mock<NebaMessaging.IQueryHandler<ListFineTemplatesQuery, IReadOnlyCollection<FineTemplateDto>>>(
            MockBehavior.Strict);
        list.Setup(h => h.HandleAsync(It.IsAny<ListFineTemplatesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        services.AddSingleton(list.Object);

        var create = new Mock<NebaMessaging.ICommandHandler<CreateFineTemplateCommand, FineTemplateId>>(MockBehavior.Strict);
        create.Setup(h => h.HandleAsync(It.IsAny<CreateFineTemplateCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FineTemplateId(TemplateId));
        services.AddSingleton(create.Object);

        var update = new Mock<NebaMessaging.ICommandHandler<UpdateFineTemplateCommand, Updated>>(MockBehavior.Strict);
        update.Setup(h => h.HandleAsync(It.IsAny<UpdateFineTemplateCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        services.AddSingleton(update.Object);

        var delete = new Mock<NebaMessaging.ICommandHandler<DeleteFineTemplateCommand, Deleted>>(MockBehavior.Strict);
        delete.Setup(h => h.HandleAsync(It.IsAny<DeleteFineTemplateCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Deleted);
        services.AddSingleton(delete.Object);
    }

    private static (HttpMethod Method, string Route, object? Body, Permissions Needs, HttpStatusCode Success) Call(string endpoint)
        => endpoint switch
        {
            "ListFineTemplates" => (HttpMethod.Get, "/fine-templates", null, Permissions.ViewFines, HttpStatusCode.OK),
            "CreateFineTemplate" => (HttpMethod.Post, "/fine-templates", CreateFineTemplateRequestFactory.Create(),
                Permissions.CreateFineTemplates, HttpStatusCode.Created),
            "UpdateFineTemplate" => (HttpMethod.Put, $"/fine-templates/{TemplateId}", UpdateFineTemplateRequestFactory.Create(),
                Permissions.EditFineTemplates, HttpStatusCode.NoContent),
            "DeleteFineTemplate" => (HttpMethod.Delete, $"/fine-templates/{TemplateId}", null,
                Permissions.DeleteFineTemplates, HttpStatusCode.NoContent),
            _ => throw new ArgumentOutOfRangeException(nameof(endpoint))
        };

    private async Task<HttpStatusCode> SendAsync(string endpoint, string? accessToken)
    {
        var ct = TestContext.Current.CancellationToken;
        var call = Call(endpoint);
        using var request = new HttpRequestMessage(call.Method, call.Route);

        if (call.Body is not null)
        {
            request.Content = JsonContent.Create(call.Body, call.Body.GetType());
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        using var response = await _client.SendAsync(request, ct);

        return response.StatusCode;
    }

    [Theory(DisplayName = "Each endpoint should answer 401 with no token, 403 without its permission and succeed with it")]
    [InlineData("ListFineTemplates")]
    [InlineData("CreateFineTemplate")]
    [InlineData("UpdateFineTemplate")]
    [InlineData("DeleteFineTemplate")]
    public async Task Endpoint_ShouldRequireItsPermission(string endpoint)
    {
        // Arrange
        var call = Call(endpoint);
        var other = TestAccessTokenFactory.Create(permissions: [Permissions.ViewOilPatterns]);
        var allowed = TestAccessTokenFactory.Create(permissions: [call.Needs]);

        // Act
        var anonymous = await SendAsync(endpoint, accessToken: null);
        var forbidden = await SendAsync(endpoint, other);
        var success = await SendAsync(endpoint, allowed);

        // Assert
        anonymous.ShouldBe(HttpStatusCode.Unauthorized);
        forbidden.ShouldBe(HttpStatusCode.Forbidden);
        success.ShouldBe(call.Success);
    }
}
