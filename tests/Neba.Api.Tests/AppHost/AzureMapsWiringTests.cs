using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;
using Aspire.Hosting.Testing;

using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.AppHost;

[IntegrationTest]
[Component("AppHost.AzureMaps")]
public sealed class AzureMapsWiringTests
{
    // Builds the model a deploy would, without starting or provisioning anything.
    private static Task<IDistributedApplicationTestingBuilder> BuildPublishModelAsync()
        => DistributedApplicationTestingBuilder.CreateAsync<Projects.Neba_AppHost>(
            ["--operation", "publish", "--publisher", "manifest", "--CustomDomains:AllowNone=true"],
            TestContext.Current.CancellationToken);

    [Fact(DisplayName = "The api should get the Maps account ID from the maps module when publishing")]
    public async Task AppModel_ShouldGiveApiTheAccountId_WhenPublishing()
    {
        // Arrange
        await using var builder = await BuildPublishModelAsync();
        var api = builder.Resources.Single(r => r.Name == "api");
        var variables = new Dictionary<string, object>();
        var context = new EnvironmentCallbackContext(
            builder.ExecutionContext, api, variables, TestContext.Current.CancellationToken);

        // Act
        foreach (var annotation in api.Annotations.OfType<EnvironmentCallbackAnnotation>())
        {
            await annotation.Callback(context);
        }

        // Assert
        var accountId = variables["AzureMaps__AccountId"].ShouldBeOfType<BicepOutputReference>();
        accountId.Resource.Name.ShouldBe("maps");
        accountId.Name.ShouldBe("mapsAccountUniqueId");
    }

    [Fact(DisplayName = "The maps module should grant its role to the api's identity when publishing")]
    public async Task AppModel_ShouldPassTheApiIdentityToMaps_WhenPublishing()
    {
        // Arrange
        await using var builder = await BuildPublishModelAsync();

        // Act
        var maps = builder.Resources.OfType<AzureBicepResource>().Single(r => r.Name == "maps");

        // Assert
        var principal = maps.Parameters["apiPrincipalId"].ShouldBeOfType<BicepOutputReference>();
        principal.Resource.Name.ShouldBe("api-identity");
        principal.Name.ShouldBe("principalId");
        // The search-only role is refused for geocode:batch; this is the Data Read and Batch role.
        maps.GetBicepTemplateString().ShouldContain("d6470a16-71bd-43ab-86b3-6f3a73f4e787");
    }
}
