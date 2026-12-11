using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Features.Memberships;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Memberships;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipsFeatureConfigurationTests
{
    [Fact(DisplayName = "AddMemberships should register MembershipYearReader as scoped")]
    public void AddMemberships_ShouldRegisterReaderAsScoped()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddMemberships();

        // Assert
        services.Single(d => d.ServiceType == typeof(MembershipYearReader)).Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }
}
