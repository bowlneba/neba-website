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
using Neba.Api.Features.Fines;
using Neba.Api.Features.Fines.CreateFineTemplate;
using Neba.Api.Features.Fines.DeleteFine;
using Neba.Api.Features.Fines.DeleteFineTemplate;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.EditFine;
using Neba.Api.Features.Fines.GetFineCounts;
using Neba.Api.Features.Fines.GiveFine;
using Neba.Api.Features.Fines.ListFines;
using Neba.Api.Features.Fines.ListFineTemplates;
using Neba.Api.Features.Fines.ListOutstandingFines;
using Neba.Api.Features.Fines.ListRegisteredBowlers;
using Neba.Api.Features.Fines.ListTournamentFines;
using Neba.Api.Features.Fines.RecordFinePayment;
using Neba.Api.Features.Fines.UndoFinePayment;
using Neba.Api.Features.Fines.UpdateFineTemplate;
using Neba.Api.Features.Fines.WaiveFine;
using Neba.Api.Features.Tournaments;
using Neba.Api.Messaging;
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
    private const string FineId = EditFineRequestFactory.ValidId;
    private const string TournamentId = ListTournamentFinesRequestFactory.ValidTournamentId;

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
            typeof(DeleteFineTemplateEndpoint),
            typeof(ListTournamentFinesEndpoint),
            typeof(ListOutstandingFinesEndpoint),
            typeof(ListRegisteredBowlersEndpoint),
            typeof(ListFinesEndpoint),
            typeof(GetFineCountsEndpoint),
            typeof(GiveFineEndpoint),
            typeof(EditFineEndpoint),
            typeof(WaiveFineEndpoint),
            typeof(DeleteFineEndpoint),
            typeof(RecordFinePaymentEndpoint),
            typeof(UndoFinePaymentEndpoint)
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

        var listTournamentFines = new Mock<NebaMessaging.IQueryHandler<ListTournamentFinesQuery, ErrorOr<IReadOnlyCollection<BowlerFineDto>>>>(MockBehavior.Strict);
        listTournamentFines.Setup(h => h.HandleAsync(It.IsAny<ListTournamentFinesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyCollection<BowlerFineDto>)[]).ToErrorOr());
        services.AddSingleton(listTournamentFines.Object);

        var listOutstandingFines = new Mock<NebaMessaging.IQueryHandler<ListOutstandingFinesQuery, ErrorOr<IReadOnlyCollection<BowlerFineDto>>>>(MockBehavior.Strict);
        listOutstandingFines.Setup(h => h.HandleAsync(It.IsAny<ListOutstandingFinesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyCollection<BowlerFineDto>)[]).ToErrorOr());
        services.AddSingleton(listOutstandingFines.Object);

        var listRegisteredBowlers = new Mock<NebaMessaging.IQueryHandler<ListRegisteredBowlersQuery, ErrorOr<IReadOnlyCollection<RegisteredBowlerDto>>>>(MockBehavior.Strict);
        listRegisteredBowlers.Setup(h => h.HandleAsync(It.IsAny<ListRegisteredBowlersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyCollection<RegisteredBowlerDto>)[]).ToErrorOr());
        services.AddSingleton(listRegisteredBowlers.Object);

        var listFines = new Mock<NebaMessaging.IQueryHandler<ListFinesQuery, PagedResult<BowlerFineDto>>>(MockBehavior.Strict);
        listFines.Setup(h => h.HandleAsync(It.IsAny<ListFinesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<BowlerFineDto>([], 0));
        services.AddSingleton(listFines.Object);

        var getFineCounts = new Mock<NebaMessaging.IQueryHandler<GetFineCountsQuery, FineCountsDto>>(MockBehavior.Strict);
        getFineCounts.Setup(h => h.HandleAsync(It.IsAny<GetFineCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(FineCountsDtoFactory.Create());
        services.AddSingleton(getFineCounts.Object);

        var giveFine = new Mock<NebaMessaging.ICommandHandler<GiveFineCommand, BowlerFineId>>(MockBehavior.Strict);
        giveFine.Setup(h => h.HandleAsync(It.IsAny<GiveFineCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BowlerFineId(GivenFineResponseFactory.ValidId));
        services.AddSingleton(giveFine.Object);

        var editFine = new Mock<NebaMessaging.ICommandHandler<EditFineCommand, Updated>>(MockBehavior.Strict);
        editFine.Setup(h => h.HandleAsync(It.IsAny<EditFineCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        services.AddSingleton(editFine.Object);

        var waiveFine = new Mock<NebaMessaging.ICommandHandler<WaiveFineCommand, Updated>>(MockBehavior.Strict);
        waiveFine.Setup(h => h.HandleAsync(It.IsAny<WaiveFineCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        services.AddSingleton(waiveFine.Object);

        var deleteFine = new Mock<NebaMessaging.ICommandHandler<DeleteFineCommand, Deleted>>(MockBehavior.Strict);
        deleteFine.Setup(h => h.HandleAsync(It.IsAny<DeleteFineCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Deleted);
        services.AddSingleton(deleteFine.Object);

        var recordFinePayment = new Mock<NebaMessaging.ICommandHandler<RecordFinePaymentCommand, Updated>>(MockBehavior.Strict);
        recordFinePayment.Setup(h => h.HandleAsync(It.IsAny<RecordFinePaymentCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        services.AddSingleton(recordFinePayment.Object);

        var undoFinePayment = new Mock<NebaMessaging.ICommandHandler<UndoFinePaymentCommand, Updated>>(MockBehavior.Strict);
        undoFinePayment.Setup(h => h.HandleAsync(It.IsAny<UndoFinePaymentCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        services.AddSingleton(undoFinePayment.Object);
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
            "ListTournamentFines" => (HttpMethod.Get, $"/tournaments/{TournamentId}/fines", null, Permissions.ViewFines, HttpStatusCode.OK),
            "ListOutstandingFines" => (HttpMethod.Get, $"/tournaments/{TournamentId}/outstanding-fines", null, Permissions.ViewFines, HttpStatusCode.OK),
            "ListRegisteredBowlers" => (HttpMethod.Get, $"/tournaments/{TournamentId}/registered-bowlers", null, Permissions.GiveFines, HttpStatusCode.OK),
            "ListFines" => (HttpMethod.Get, "/fines?year=2027", null, Permissions.ViewFines, HttpStatusCode.OK),
            "GetFineCounts" => (HttpMethod.Get, "/fines/counts", null, Permissions.ViewFines, HttpStatusCode.OK),
            "GiveFine" => (HttpMethod.Post, $"/tournaments/{TournamentId}/fines", GiveFineRequestFactory.Create(),
                Permissions.GiveFines, HttpStatusCode.Created),
            "EditFine" => (HttpMethod.Put, $"/fines/{FineId}", EditFineRequestFactory.Create(),
                Permissions.EditFines, HttpStatusCode.NoContent),
            "WaiveFine" => (HttpMethod.Put, $"/fines/{FineId}/waiver", WaiveFineRequestFactory.Create(),
                Permissions.WaiveFines, HttpStatusCode.NoContent),
            "DeleteFine" => (HttpMethod.Delete, $"/fines/{FineId}?version=731", null,
                Permissions.DeleteFines, HttpStatusCode.NoContent),
            "RecordFinePayment" => (HttpMethod.Put, $"/fines/{FineId}/payment", RecordFinePaymentRequestFactory.Create(),
                Permissions.RecordFinePayments, HttpStatusCode.NoContent),
            "UndoFinePayment" => (HttpMethod.Delete, $"/fines/{FineId}/payment?version=731", null,
                Permissions.RecordFinePayments, HttpStatusCode.NoContent),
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
    [InlineData("ListFineTemplates", TestDisplayName = "ListFineTemplates")]
    [InlineData("CreateFineTemplate", TestDisplayName = "CreateFineTemplate")]
    [InlineData("UpdateFineTemplate", TestDisplayName = "UpdateFineTemplate")]
    [InlineData("DeleteFineTemplate", TestDisplayName = "DeleteFineTemplate")]
    [InlineData("ListTournamentFines", TestDisplayName = "ListTournamentFines")]
    [InlineData("ListOutstandingFines", TestDisplayName = "ListOutstandingFines")]
    [InlineData("ListRegisteredBowlers", TestDisplayName = "ListRegisteredBowlers")]
    [InlineData("ListFines", TestDisplayName = "ListFines")]
    [InlineData("GetFineCounts", TestDisplayName = "GetFineCounts")]
    [InlineData("GiveFine", TestDisplayName = "GiveFine")]
    [InlineData("EditFine", TestDisplayName = "EditFine")]
    [InlineData("WaiveFine", TestDisplayName = "WaiveFine")]
    [InlineData("DeleteFine", TestDisplayName = "DeleteFine")]
    [InlineData("RecordFinePayment", TestDisplayName = "RecordFinePayment")]
    [InlineData("UndoFinePayment", TestDisplayName = "UndoFinePayment")]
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