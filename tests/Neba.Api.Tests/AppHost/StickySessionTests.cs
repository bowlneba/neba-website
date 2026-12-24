using System.Reflection;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;
using Aspire.Hosting.Testing;

using Azure.Provisioning.AppContainers;

using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.AppHost;

/// <summary>
/// A Blazor circuit lives on one copy of the website, so a visitor must keep reaching that copy.
/// </summary>
[IntegrationTest]
[Component("AppHost.StickySessions")]
public sealed class StickySessionTests
{
    [Theory(DisplayName = "Only the website's ingress should keep a visitor on one copy when publishing")]
    [InlineData("web", true, TestDisplayName = "web")]
    [InlineData("api", false, TestDisplayName = "api")]
    public async Task AppModel_ShouldUseStickySessions_OnlyForWeb(string resourceName, bool expected)
    {
        // Arrange
        // Builds the model a deploy would, without starting or provisioning anything.
        await using var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Neba_AppHost>(
            ["--operation", "publish", "--publisher", "manifest", "--CustomDomains:AllowNone=true"],
            TestContext.Current.CancellationToken);
        var resource = builder.Resources.Single(r => r.Name == resourceName);
        var customization = resource.Annotations.OfType<AzureContainerAppCustomizationAnnotation>().Single();
        var app = new ContainerApp("app") { Configuration = new() { Ingress = new() } };

        // Act
        customization.Configure(CreateInfrastructure(), app);

        // Assert
        var sticky = app.Configuration.Ingress.StickySessionsAffinity is { IsEmpty: false } affinity
            && affinity.Value == StickySessionAffinity.Sticky;
        sticky.ShouldBe(expected);
    }

    // Aspire builds this only while publishing, and its constructor is not public.
    private static AzureResourceInfrastructure CreateInfrastructure()
    {
        var provisioning = new AzureProvisioningResource("sticky-test", _ => { });

        return (AzureResourceInfrastructure)Activator.CreateInstance(
            typeof(AzureResourceInfrastructure),
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
            binder: null,
            args: [provisioning, provisioning.Name],
            culture: null)!;
    }
}
