using System.Net;

using Azure.Core;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Neba.Api.AzureMaps;
using Neba.Api.Geography;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Geography;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.AzureMaps;

[IntegrationTest]
[Component("AzureMaps")]
public sealed class AzureMapsConfigurationTests
{
    private static WebApplicationBuilder CreateBuilder(string? accountId)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["AzureMaps:AccountId"] = accountId });
        return builder;
    }

    // As in the running app: service defaults give every client the standard handler before AddAzureMaps runs.
    private static ServiceProvider BuildWithStub(StubHttpMessageHandler stub)
    {
        var builder = CreateBuilder("maps-account-id");
        builder.Services.ConfigureHttpClientDefaults(client => client.AddStandardResilienceHandler());
        builder.AddAzureMaps();

        var credential = new Mock<TokenCredential>(MockBehavior.Strict);
        credential
            .Setup(c => c.GetTokenAsync(It.IsAny<TokenRequestContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessToken("the-token", DateTimeOffset.MaxValue));
        builder.Services.AddKeyedSingleton<TokenCredential>(AzureMapsConfiguration.CredentialKey, credential.Object);
        builder.Services.AddHttpClient(nameof(IAddressGeocoder)).ConfigurePrimaryHttpMessageHandler(() => stub);

        return builder.Services.BuildServiceProvider();
    }

    [Fact(DisplayName = "AddAzureMaps should bind the account ID")]
    public void AddAzureMaps_ShouldBindAccountId()
    {
        // Arrange
        var builder = CreateBuilder("maps-account-id");

        // Act
        builder.AddAzureMaps();

        // Assert
        using var provider = builder.Services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<AzureMapsGeocodingSettings>>().Value.AccountId.ShouldBe("maps-account-id");
    }

    [Fact(DisplayName = "AddAzureMaps should start with a blank account ID and report lookup as not available")]
    public async Task AddAzureMaps_ShouldAllowBlankAccountId()
    {
        // Arrange
        var builder = CreateBuilder(string.Empty);
        builder.AddAzureMaps();
        await using var provider = builder.Services.BuildServiceProvider();

        // Act
        var result = await provider.GetRequiredService<IAddressGeocoder>()
            .SearchAsync(AddressSearchFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
    }

    [Fact(DisplayName = "A lookup should be retried once, with the account ID and token on the request")]
    public async Task SearchAsync_ShouldRetryOnce()
    {
        // Arrange
        using var stub = new StubHttpMessageHandler();
        stub.Respond(HttpStatusCode.InternalServerError).Respond(HttpStatusCode.OK, GeocodeResponses.Batch());
        await using var provider = BuildWithStub(stub);

        // Act
        var result = await provider.GetRequiredService<IAddressGeocoder>()
            .SearchAsync(AddressSearchFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        stub.Requests.Count.ShouldBe(2);
        stub.Requests[1].Headers["Authorization"].ShouldBe("Bearer the-token");
        stub.Requests[1].Headers["x-ms-client-id"].ShouldBe("maps-account-id");
    }

    [Fact(DisplayName = "A lookup should not be tried a third time, so the default handler is gone")]
    public async Task SearchAsync_ShouldGiveUpAfterTwoAttempts()
    {
        // Arrange
        using var stub = new StubHttpMessageHandler();

        for (var i = 0; i < 4; i++)
        {
            stub.Respond(HttpStatusCode.InternalServerError);
        }

        await using var provider = BuildWithStub(stub);

        // Act
        var result = await provider.GetRequiredService<IAddressGeocoder>()
            .SearchAsync(AddressSearchFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
        stub.Requests.Count.ShouldBe(2);
    }
}
