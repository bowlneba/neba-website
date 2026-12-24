using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Compression;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.StreamTournamentChanges;
using Neba.Api.LiveUpdates;
using Neba.Api.RateLimiting;
using Neba.Api.Versioning;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.LiveUpdates;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.Tournaments.StreamTournamentChanges;

// A real host, because the framework writes the stream: headers, compression, a reader leaving and shutdown.
[IntegrationTest]
[Component("Tournaments")]
public sealed class StreamTournamentChangesEndpointTests : IAsyncLifetime
{
    private const string LoopbackAddress = "127.0.0.1";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly TournamentId _tournamentId = TournamentId.New();
    private readonly LiveUpdateHub _hub = new();
    private readonly FakeLogCollector _logs = new();
    private readonly Mock<NebaMessaging.IQueryHandler<TournamentExistsQuery, bool>> _handler = new(MockBehavior.Strict);
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Stopped, never disposed: see DeleteArticleEndpointAuthorizationTests.")]
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    private Uri Route => new($"/tournaments/{_tournamentId}/changes", UriKind.Relative);

    public async ValueTask InitializeAsync()
    {
        _handler
            .Setup(h => h.HandleAsync(It.IsAny<TournamentExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TournamentExistsQuery query, CancellationToken _) => query.Id == _tournamentId);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["AllowedHosts"] = "*" });
        builder.Logging.ClearProviders();
#pragma warning disable CA2000 // The logging factory owns the provider.
        builder.Logging.AddProvider(new FakeLoggerProvider(_logs));
#pragma warning restore CA2000

        builder.Services
            .AddSingleton(_handler.Object)
            .AddSingleton(_hub)
            .AddSingleton(TimeProvider.System);
        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(StreamTournamentChangesEndpoint).Assembly];
                options.Filter = type => type == typeof(StreamTournamentChangesEndpoint)
                    || type == typeof(StreamTournamentChangesRequestValidator);
            })
            .AddVersioning();
        builder.Services.AddRateLimiting(builder.Configuration);
        builder.Services.AddPublicResponseCompression();

        _app = builder.Build();
        _app.UsePublicResponseCompression();
        _app.UseRateLimiter();

        // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled here.
        _app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await _app.StartAsync();

        var address = _app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();
        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    // Stopped, never disposed - see DeleteArticleEndpointAuthorizationTests.
    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.StopAsync();
    }

    [Fact(DisplayName = "The stream should be uncompressed and say it is listening, then what changed")]
    public async Task Stream_ShouldSendListeningThenChanged_WhenSomethingIsPublished()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(HttpMethod.Get, Route);
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));

        // Act
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
        var first = await NextEventAsync(reader, ct);
        _hub.Publish(LiveUpdateFactory.Create(tournamentId: _tournamentId));
        var second = await NextEventAsync(reader, ct);

        // Assert
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/event-stream");
        response.Content.Headers.ContentEncoding.ShouldBeEmpty();
        first.ShouldBe("listening");
        second.ShouldBe("changed");
    }

    [Fact(DisplayName = "A reader that leaves should free its place and log no error")]
    public async Task Stream_ShouldFreeItsPlace_WhenTheReaderLeaves()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var others = Enumerable.Range(0, LiveUpdateHub.MaxStreamsPerAddress - 1)
            .Select(_ => _hub.Subscribe(_tournamentId, LoopbackAddress))
            .ToList();
        var response = await _client.GetAsync(Route, HttpCompletionOption.ResponseHeadersRead, ct);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
        await NextEventAsync(reader, ct);

        // Act
        response.Dispose();
        var freed = await PlaceFreedAsync(ct);

        // Assert
        others.ShouldAllBe(subscription => subscription != null);
        freed.ShouldBeTrue();
        _logs.GetSnapshot().ShouldNotContain(record => record.Level >= LogLevel.Error);
    }

    [Fact(DisplayName = "Stopping the host should end an open stream within 5 seconds")]
    public async Task Stream_ShouldEnd_WhenTheHostStops()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var response = await _client.GetAsync(Route, HttpCompletionOption.ResponseHeadersRead, ct);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
        await NextEventAsync(reader, ct);

        // Act
        var stopping = _app.StopAsync(ct);
        var rest = reader.ReadToEndAsync(ct);

        // Assert
        (await rest.WaitAsync(TimeSpan.FromSeconds(5), ct)).ShouldNotBeNull();
        await stopping;
    }

    [Fact(DisplayName = "An unknown tournament should get 404")]
    public async Task Stream_ShouldReturn404_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var unknown = new Uri($"/tournaments/{TournamentId.New()}/changes", UriKind.Relative);

        // Act
        using var response = await _client.GetAsync(unknown, ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "A full copy of the API should answer 503")]
    public async Task Stream_ShouldReturn503_WhenTheAddressHasItsShare()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var open = Enumerable.Range(0, LiveUpdateHub.MaxStreamsPerAddress)
            .Select(_ => _hub.Subscribe(_tournamentId, LoopbackAddress))
            .ToList();

        // Act
        using var response = await _client.GetAsync(Route, ct);

        // Assert
        open.ShouldAllBe(subscription => subscription != null);
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    private static async Task<string> NextEventAsync(StreamReader reader, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Patience);

        while (await reader.ReadLineAsync(timeout.Token) is { } line)
        {
            if (line.StartsWith("event:", StringComparison.Ordinal))
            {
                return line["event:".Length..].Trim();
            }
        }

        throw new InvalidOperationException("The stream ended before its next event.");
    }

    private async Task<bool> PlaceFreedAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Patience);

        while (!timeout.IsCancellationRequested)
        {
            if (_hub.Subscribe(_tournamentId, LoopbackAddress) is { } subscription)
            {
                subscription.Dispose();
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), ct);
        }

        return false;
    }
}
