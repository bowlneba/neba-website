using System.Text.Json;

using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Caching;
using Neba.TestFactory.Attributes;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Caching;

[UnitTest]
[Component("Infrastructure.Caching")]
public sealed class CachingConfigurationTests
{
    [Fact(DisplayName = "AddCaching registers IFusionCache and IDistributedCache")]
    public void AddCaching_RegistersExpectedServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCaching();

        // Assert
        services.ShouldContain(d => d.ServiceType == typeof(IFusionCache));
        services.ShouldContain(d => d.ServiceType == typeof(IDistributedCache));
    }

    [Fact(DisplayName = "AddCaching serializer options keep value tuple data through a round trip")]
    public void AddCaching_SerializerOptions_ShouldRoundTripValueTuple()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddCaching();
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredKeyedService<JsonSerializerOptions>(HybridCacheSerializerOptionsKey.Key);

        // Act
        var json = JsonSerializer.Serialize((Position: 1, Name: "a"), options);
        var result = JsonSerializer.Deserialize<(int Position, string Name)>(json, options);

        // Assert
        result.ShouldBe((1, "a"));
    }
}
