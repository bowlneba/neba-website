using System.Net;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

using Neba.Api.Contracts.Stats;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Services;

[UnitTest]
[Component("Website.Services")]
public sealed class ApiServicesCompressionTests
{
    [Fact(DisplayName = "API clients should ask for compressed responses and decompress them")]
    public void ApiClient_ShouldDecompressResponses()
    {
        // Arrange
        HttpMessageHandler? primary = null;
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();
        services.AddApiServices(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["NebaApi:BaseUrl"] = "https://api.example.com" })
            .Build());
        services.PostConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => primary = builder.PrimaryHandler));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        // Act
        scope.ServiceProvider.GetRequiredService<IStatsApi>();

        // Assert
        primary.ShouldBeOfType<SocketsHttpHandler>().AutomaticDecompression.ShouldBe(DecompressionMethods.All);
    }
}
