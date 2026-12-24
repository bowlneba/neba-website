using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.LiveUpdates;

[UnitTest]
[Component("Website.LiveUpdates")]
public sealed class LiveUpdatesConfigurationTests
{
    [Fact(DisplayName = "The stream services should resolve, and their client have no time limit")]
    public async Task AddLiveUpdates_ShouldRegisterStreamsAndAnUntimedClient()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new NebaApiConfiguration { BaseUrl = new Uri("https://api.example.test") });

        // Act
        services.AddLiveUpdates();
        await using var provider = services.BuildServiceProvider();
        using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(TournamentChangeSource.ClientName);

        // Assert
        provider.GetRequiredService<ITournamentChangeStreams>().ShouldBeOfType<TournamentChangeStreams>();
        client.Timeout.ShouldBe(Timeout.InfiniteTimeSpan);
        client.BaseAddress.ShouldBe(new Uri("https://api.example.test"));
    }
}
