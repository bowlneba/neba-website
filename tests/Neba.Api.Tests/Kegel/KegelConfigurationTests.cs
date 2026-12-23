using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Neba.Api.Kegel;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Kegel;

[IntegrationTest]
[Component("Kegel")]
public sealed class KegelConfigurationTests
{
    private static WebApplicationBuilder CreateBuilder(string? baseAddress = "https://patternlibrary.kegel.net/")
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Kegel:BaseAddress"] = baseAddress });
        return builder;
    }

    // As in the running app: service defaults give every client the standard handler before this one is added.
    private static async Task<KegelCheckResult> CheckThroughPipelineAsync(StubHttpMessageHandler stub)
    {
        var builder = CreateBuilder();
        builder.Services.ConfigureHttpClientDefaults(client => client.AddStandardResilienceHandler());
        builder.AddKegelPatternLibrary();
        builder.Services.AddHttpClient(nameof(IKegelPatternLibrary)).ConfigurePrimaryHttpMessageHandler(() => stub);
        await using var provider = builder.Services.BuildServiceProvider();

        return await provider.GetRequiredService<IKegelPatternLibrary>()
            .CheckAsync(Guid.NewGuid(), KegelPages.PatternName, TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "A good ID should be accepted when a later try succeeds")]
    [InlineData(HttpStatusCode.NotFound, TestDisplayName = "after a 404")]
    [InlineData(HttpStatusCode.InternalServerError, TestDisplayName = "after a 500")]
    public async Task CheckAsync_ShouldRetry_ThenSucceed(HttpStatusCode first)
    {
        // Arrange
        using var stub = new StubHttpMessageHandler();
        stub.Respond(first).Respond(HttpStatusCode.OK, KegelPages.Pattern);

        // Act
        var result = await CheckThroughPipelineAsync(stub);

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.Matched);
        stub.Requests.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "A good ID should be accepted when a try after a redirect to 404 succeeds")]
    public async Task CheckAsync_ShouldRetry_AfterRedirectTo404()
    {
        // Arrange
        using var stub = new StubHttpMessageHandler();
        stub.Redirect("/404").Respond(HttpStatusCode.OK, KegelPages.Pattern);

        // Act
        var result = await CheckThroughPipelineAsync(stub);

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.Matched);
        stub.Requests.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "A missing ID should be rejected after three tries")]
    public async Task CheckAsync_ShouldReturnNotFound_AfterThreeTries()
    {
        // Arrange
        using var stub = new StubHttpMessageHandler();
        stub.Redirect("/404").Redirect("/404").Redirect("/404");

        // Act
        var result = await CheckThroughPipelineAsync(stub);

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotFound);
        stub.Requests.Count.ShouldBe(3);
    }

    [Fact(DisplayName = "The client should not follow redirects")]
    public async Task AddKegelPatternLibrary_ShouldTurnRedirectsOff()
    {
        // Arrange
        var builder = CreateBuilder();
        builder.AddKegelPatternLibrary();
        await using var provider = builder.Services.BuildServiceProvider();

        // Act
        var handler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(nameof(IKegelPatternLibrary));

        while (handler is DelegatingHandler { InnerHandler: { } inner })
        {
            handler = inner;
        }

        // Assert
        handler.ShouldBeOfType<SocketsHttpHandler>().AllowAutoRedirect.ShouldBeFalse();
    }

    [Fact(DisplayName = "AddKegelPatternLibrary should refuse a missing base address")]
    public async Task AddKegelPatternLibrary_ShouldRequireBaseAddress()
    {
        // Arrange
        var builder = CreateBuilder(baseAddress: null);
        builder.AddKegelPatternLibrary();
        await using var provider = builder.Services.BuildServiceProvider();

        // Act
        Action act = () => _ = provider.GetRequiredService<IOptions<KegelSettings>>().Value;

        // Assert
        act.ShouldThrow<OptionsValidationException>();
    }
}