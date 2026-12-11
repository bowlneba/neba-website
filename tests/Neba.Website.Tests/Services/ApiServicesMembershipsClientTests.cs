using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Memberships;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Services;

[UnitTest]
[Component("Website.Services")]
public sealed class ApiServicesMembershipsClientTests
{
    [Fact(DisplayName = "AddApiServices should register the memberships client")]
    public void AddApiServices_ShouldRegisterMembershipsClient()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();
        services.AddApiServices(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["NebaApi:BaseUrl"] = "https://api.example.com" })
            .Build());
        using var provider = services.BuildServiceProvider();

        // Act
        var client = provider.GetService<IMembershipsApi>();

        // Assert
        client.ShouldNotBeNull();
    }
}
