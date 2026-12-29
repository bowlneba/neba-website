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
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.AddTournamentArtifact;
using Neba.Api.Features.Tournaments.DeleteTournamentArtifact;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.DownloadTournamentArtifact;
using Neba.Api.Features.Tournaments.EditTournamentArtifact;
using Neba.Api.Features.Tournaments.ListTournamentArtifacts;
using Neba.Api.Features.Tournaments.UploadTournamentArtifactFile;
using Neba.Api.Security;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

using Npgsql;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments;

/// <summary>Who may call each tournament artifact endpoint, through the real security pipeline.</summary>
[IntegrationTest]
[Component("Tournaments")]
[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
public sealed class TournamentArtifactEndpointsAuthorizationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string TournamentId = TournamentArtifactIds.ValidTournamentId;
    private const string ArtifactId = TournamentArtifactIds.ValidArtifactId;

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
            typeof(ListTournamentArtifactsEndpoint),
            typeof(DownloadTournamentArtifactEndpoint),
            typeof(UploadTournamentArtifactFileEndpoint),
            typeof(AddTournamentArtifactEndpoint),
            typeof(EditTournamentArtifactEndpoint),
            typeof(DeleteTournamentArtifactEndpoint)
        ];

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(ListTournamentArtifactsEndpoint).Assembly];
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
        var list = new Mock<NebaMessaging.IQueryHandler<ListTournamentArtifactsQuery, ErrorOr<IReadOnlyCollection<TournamentArtifactDto>>>>(MockBehavior.Strict);
        list.Setup(h => h.HandleAsync(It.IsAny<ListTournamentArtifactsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyCollection<TournamentArtifactDto>)[TournamentArtifactDtoFactory.Create(audience: "StaffOnly")]).ToErrorOr());
        services.AddSingleton(list.Object);

        // A staff-only file: the handler gets it only when the caller may see it.
        var download = new Mock<NebaMessaging.IQueryHandler<DownloadTournamentArtifactQuery, ErrorOr<TournamentArtifactFileDto>>>(MockBehavior.Strict);
        download.Setup(h => h.HandleAsync(It.IsAny<DownloadTournamentArtifactQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DownloadTournamentArtifactQuery query, CancellationToken _) => query.IncludeStaffOnly
                ? new TournamentArtifactFileDto([1], "application/pdf", "Cut sheet.pdf")
                : Error.NotFound());
        services.AddSingleton(download.Object);

        var staging = new Mock<IUploadStagingService>(MockBehavior.Strict);
        staging
            .Setup(s => s.StageUploadAsync(
                It.IsAny<IFormFile>(), It.IsAny<string>(), It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TournamentArtifactFactory.CreateFile());
        services.AddSingleton(staging.Object);

        var storage = new Mock<IFileStorageService>(MockBehavior.Strict);
        storage.Setup(s => s.GetBlobUri(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new Uri("https://storage.example.com/file.pdf"));
        services.AddSingleton(storage.Object);

        var add = new Mock<NebaMessaging.ICommandHandler<AddTournamentArtifactCommand, TournamentArtifactId>>(MockBehavior.Strict);
        add.Setup(h => h.HandleAsync(It.IsAny<AddTournamentArtifactCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TournamentArtifactId(ArtifactId));
        services.AddSingleton(add.Object);

        var edit = new Mock<NebaMessaging.ICommandHandler<EditTournamentArtifactCommand, Updated>>(MockBehavior.Strict);
        edit.Setup(h => h.HandleAsync(It.IsAny<EditTournamentArtifactCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Updated);
        services.AddSingleton(edit.Object);

        var delete = new Mock<NebaMessaging.ICommandHandler<DeleteTournamentArtifactCommand, Deleted>>(MockBehavior.Strict);
        delete.Setup(h => h.HandleAsync(It.IsAny<DeleteTournamentArtifactCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Deleted);
        services.AddSingleton(delete.Object);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string route, string? accessToken, HttpContent? body = null)
    {
        using var request = new HttpRequestMessage(method, route);
        request.Content = body;

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static string Token(Permissions permission)
        => TestAccessTokenFactory.Create(permissions: [permission]);

    private static string? CallerToken(bool signedIn, bool mayView)
    {
        if (!signedIn)
        {
            return null;
        }

        return Token(mayView ? Permissions.ViewTournamentArtifacts : Permissions.ViewOilPatterns);
    }

    [Theory(DisplayName = "A staff-only download should answer 404 without View and 200 with it")]
    [InlineData(false, false, HttpStatusCode.NotFound, TestDisplayName = "anonymous")]
    [InlineData(true, false, HttpStatusCode.NotFound, TestDisplayName = "signed in without View")]
    [InlineData(true, true, HttpStatusCode.OK, TestDisplayName = "with View")]
    public async Task Download_ShouldNeedViewForStaffOnlyFiles(bool signedIn, bool mayView, HttpStatusCode expected)
    {
        // Arrange
        var token = CallerToken(signedIn, mayView);

        // Act
        using var response = await SendAsync(HttpMethod.Get, $"/tournaments/{TournamentId}/artifacts/{ArtifactId}/file", token);

        // Assert
        response.StatusCode.ShouldBe(expected);
    }

    [Theory(DisplayName = "The list should be open to all and show staff-only files only with View")]
    [InlineData(false, false, false, TestDisplayName = "anonymous")]
    [InlineData(true, false, false, TestDisplayName = "signed in without View")]
    [InlineData(true, true, true, TestDisplayName = "with View")]
    public async Task List_ShouldShowStaffOnlyFilesOnlyWithView(bool signedIn, bool mayView, bool expected)
    {
        // Arrange
        var token = CallerToken(signedIn, mayView);

        // Act
        using var response = await SendAsync(HttpMethod.Get, $"/tournaments/{TournamentId}/artifacts", token);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.Contains(ArtifactId, StringComparison.Ordinal).ShouldBe(expected);
    }

    private static (HttpMethod Method, string Route, Func<HttpContent?> Body, Permissions Needs, HttpStatusCode Success) Call(string endpoint)
        => endpoint switch
        {
            "UploadTournamentArtifactFile" => (HttpMethod.Post, "/tournaments/artifacts/files", PdfForm,
                Permissions.UploadTournamentArtifacts, HttpStatusCode.OK),
            "AddTournamentArtifact" => (HttpMethod.Post, $"/tournaments/{TournamentId}/artifacts",
                () => JsonContent.Create(AddTournamentArtifactRequestFactory.Create()),
                Permissions.UploadTournamentArtifacts, HttpStatusCode.Created),
            "EditTournamentArtifact" => (HttpMethod.Put, $"/tournaments/{TournamentId}/artifacts/{ArtifactId}",
                () => JsonContent.Create(EditTournamentArtifactRequestFactory.Create()),
                Permissions.EditTournamentArtifacts, HttpStatusCode.NoContent),
            "DeleteTournamentArtifact" => (HttpMethod.Delete, $"/tournaments/{TournamentId}/artifacts/{ArtifactId}",
                () => null,
                Permissions.DeleteTournamentArtifacts, HttpStatusCode.NoContent),
            _ => throw new ArgumentOutOfRangeException(nameof(endpoint))
        };

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The form disposes its parts, and the request disposes the form.")]
    private static MultipartFormDataContent PdfForm()
    {
        var file = new ByteArrayContent([1, 2, 3]);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");

        return new MultipartFormDataContent { { file, "File", "standings.pdf" } };
    }

    [Theory(DisplayName = "Each write should answer 401 with no token, 403 without its permission and succeed with it")]
    [InlineData("UploadTournamentArtifactFile", TestDisplayName = "UploadTournamentArtifactFile")]
    [InlineData("AddTournamentArtifact", TestDisplayName = "AddTournamentArtifact")]
    [InlineData("EditTournamentArtifact", TestDisplayName = "EditTournamentArtifact")]
    [InlineData("DeleteTournamentArtifact", TestDisplayName = "DeleteTournamentArtifact")]
    public async Task Write_ShouldRequireItsPermission(string endpoint)
    {
        // Arrange
        var call = Call(endpoint);

        // Act
        using var anonymous = await SendAsync(call.Method, call.Route, null, call.Body());
        using var forbidden = await SendAsync(call.Method, call.Route, Token(Permissions.ViewOilPatterns), call.Body());
        using var success = await SendAsync(call.Method, call.Route, Token(call.Needs), call.Body());

        // Assert
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        forbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        success.StatusCode.ShouldBe(call.Success);
    }
}
