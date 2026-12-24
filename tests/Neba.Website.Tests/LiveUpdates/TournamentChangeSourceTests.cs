using System.Net;
using System.Net.ServerSentEvents;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.LiveUpdates;

[UnitTest]
[Component("Website.LiveUpdates")]
public sealed class TournamentChangeSourceTests
{
    private const string TournamentId = "01JX0000000000000000000001";

    // Exactly what the API writes, empty id and retry lines included.
    private const string StreamText =
        "id: \nevent: listening\ndata: {\"kind\":\"\"}\nretry: \n\n"
        + "id: \nevent: changed\ndata: {\"kind\":\"lanes\"}\nretry: \n\n"
        + "id: \nevent: heartbeat\ndata: {\"kind\":\"\"}\nretry: \n\n";

    [Fact(DisplayName = "The API's text should read as its three events")]
    public async Task OpenAsync_ShouldReadEachEvent_FromTheTextTheApiWrites()
    {
        // Arrange
        using var handler = new StubHttpMessageHandler();
        handler.Respond(HttpStatusCode.OK, StreamText);
        await using var provider = BuildProvider(handler);

        // Act
        var events = await ReadAsync(provider);

        // Assert
        events.Select(item => item.EventType).ShouldBe(["listening", "changed", "heartbeat"]);
        events[1].Data.ShouldBe("{\"kind\":\"lanes\"}");
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Uri!.AbsolutePath.ShouldBe($"/tournaments/{TournamentId}/changes");
    }

    [Theory(DisplayName = "A stream the API will not open should throw, with no retry of its own")]
    [InlineData(HttpStatusCode.NotFound, TestDisplayName = "404")]
    [InlineData(HttpStatusCode.ServiceUnavailable, TestDisplayName = "503")]
    public async Task OpenAsync_ShouldThrowAfterOneTry_WhenTheApiRefuses(HttpStatusCode status)
    {
        // Arrange
        using var handler = new StubHttpMessageHandler();
        handler.Respond(status).Respond(status);
        await using var provider = BuildProvider(handler);

        // Act
        var exception = await Record.ExceptionAsync(async () => await ReadAsync(provider));

        // Assert
        exception.ShouldBeOfType<HttpRequestException>();
        handler.Requests.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A stream should carry no visitor's address or sign-in token")]
    public async Task OpenAsync_ShouldSendNoVisitorHeaders()
    {
        // Arrange
        using var handler = new StubHttpMessageHandler();
        handler.Respond(HttpStatusCode.OK, StreamText);
        await using var provider = BuildProvider(handler);

        // Act
        await ReadAsync(provider);

        // Assert
        var headers = handler.Requests.ShouldHaveSingleItem().Headers;
        headers.Keys.ShouldNotContain("X-Forwarded-For");
        headers.Keys.ShouldNotContain("Authorization");
    }

    private static ServiceProvider BuildProvider(StubHttpMessageHandler handler)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new NebaApiConfiguration { BaseUrl = new Uri("https://api.example.test") });

        // As the service defaults do for every client.
        services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());
        services.AddLiveUpdates();
        services.AddHttpClient(TournamentChangeSource.ClientName).ConfigurePrimaryHttpMessageHandler(() => handler);

        return services.BuildServiceProvider();
    }

    private static async Task<List<SseItem<string>>> ReadAsync(ServiceProvider provider)
    {
        var events = new List<SseItem<string>>();

        await foreach (var item in provider.GetRequiredService<ITournamentChangeSource>()
            .OpenAsync(TournamentId, TestContext.Current.CancellationToken))
        {
            events.Add(item);
        }

        return events;
    }
}
