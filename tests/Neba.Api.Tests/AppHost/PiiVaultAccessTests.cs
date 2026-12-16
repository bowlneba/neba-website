using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;
using Aspire.Hosting.Testing;

using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.AppHost;

/// <summary>
/// Only the api may reach the vault that holds the keys for sensitive data (ADR-0011).
/// </summary>
[IntegrationTest]
[Component("AppHost.PiiVaultAccess")]
public sealed class PiiVaultAccessTests
{
    private const string PiiVault = "piivault";

    // Builds the model a deploy would, without starting or provisioning anything.
    private static Task<IDistributedApplicationTestingBuilder> BuildPublishModelAsync(string environment = "Production")
        => DistributedApplicationTestingBuilder.CreateAsync<Projects.Neba_AppHost>(
            ["--operation", "publish", "--publisher", "manifest", "--CustomDomains:AllowNone=true", "--environment", environment],
            TestContext.Current.CancellationToken);

    private static bool ReferencesPiiVault(IResource resource)
        => resource.Annotations.OfType<ResourceRelationshipAnnotation>().Any(a => a.Resource.Name == PiiVault);

    private static bool HasPiiVaultRole(IResource resource)
        => resource.Annotations.OfType<RoleAssignmentAnnotation>().Any(a => a.Target.Name == PiiVault);

    [Fact(DisplayName = "Only the api should reference the PII vault or hold a role on it")]
    public async Task AppModel_ShouldGiveOnlyTheApiAccess_WhenPublishing()
    {
        // Arrange
        await using var builder = await BuildPublishModelAsync();
        var apps = builder.Resources.Where(r => r is ProjectResource || r.Name is "api" or "web").ToList();

        // Act
        var referencing = apps.Where(ReferencesPiiVault).Select(r => r.Name).ToList();
        var holdingRoles = apps.Where(HasPiiVaultRole).Select(r => r.Name).ToList();

        // Assert
        apps.Select(r => r.Name).ShouldContain("web");
        referencing.ShouldBe(["api"]);
        holdingRoles.ShouldBe(["api"]);
    }

    [Theory(DisplayName = "Hash keys, the Software write login and the TaxBandits keys should be stored in the PII vault only when publishing")]
    [InlineData("Legacy--WriteUsername", TestDisplayName = "User")]
    [InlineData("Legacy--WritePassword", TestDisplayName = "Password")]
    [InlineData("Encryption--Keys--BowlerPii--HashKey", TestDisplayName = "Bowler PII hash key")]
    [InlineData("Encryption--Keys--AuthenticatorSecrets--HashKey", TestDisplayName = "Authenticator secrets hash key")]
    [InlineData("TaxBandits--ClientId", TestDisplayName = "TaxBandits client id")]
    [InlineData("TaxBandits--ClientSecret", TestDisplayName = "TaxBandits client secret")]
    [InlineData("TaxBandits--UserToken", TestDisplayName = "TaxBandits user token")]
    [InlineData("TaxBandits--ReferenceId", TestDisplayName = "TaxBandits reference id")]
    [InlineData("TaxBandits--PayerBusinessId", TestDisplayName = "TaxBandits payer business id")]
    [InlineData("TaxBandits--PayerContactFirstName", TestDisplayName = "TaxBandits payer first name")]
    [InlineData("TaxBandits--PayerContactLastName", TestDisplayName = "TaxBandits payer last name")]
    [InlineData("TaxBandits--PayerContactPhone", TestDisplayName = "TaxBandits payer phone")]
    [InlineData("TaxBandits--PayerContactEmail", TestDisplayName = "TaxBandits payer email")]
    public async Task AppModel_ShouldStoreTheSecretInThePiiVaultOnly_WhenPublishing(string secretName)
    {
        // Arrange
        await using var builder = await BuildPublishModelAsync();

        // Act
        var vaults = builder.Resources.OfType<AzureKeyVaultSecretResource>()
            .Where(s => s.SecretName == secretName)
            .Select(s => s.Parent.Name)
            .ToList();

        // Assert
        vaults.ShouldBe([PiiVault]);
    }

    [Fact(DisplayName = "Use of the PII vault should be audited when publishing")]
    public async Task AppModel_ShouldAuditThePiiVault_WhenPublishing()
    {
        // Arrange
        await using var builder = await BuildPublishModelAsync();

        // Act
        var audit = builder.Resources.OfType<AzureBicepResource>().SingleOrDefault(r => r.Name == "piivaultaudit");

        // Assert
        audit.ShouldNotBeNull();
        audit.Parameters["keyVaultName"].ShouldBeOfType<BicepOutputReference>().Resource.Name.ShouldBe(PiiVault);
        audit.Parameters.Keys.ShouldContain("workspaceId");
    }

    [Theory(DisplayName = "Each data boundary should have its own key in the PII vault when publishing")]
    [InlineData("bowlerpiikey", "bowlerpii-key", "Encryption__Keys__BowlerPii__KeyVaultKeyUri", TestDisplayName = "Bowler PII")]
    [InlineData("authenticatorkey", "authenticator-key", "Encryption__Keys__AuthenticatorSecrets__KeyVaultKeyUri", TestDisplayName = "Authenticator secrets")]
    public async Task AppModel_ShouldGiveTheApiEachKey_WhenPublishing(string resourceName, string keyName, string variable)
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
        var keyUri = variables[variable].ShouldBeOfType<BicepOutputReference>();
        keyUri.Resource.Name.ShouldBe(resourceName);
        keyUri.Name.ShouldBe("keyUriWithVersion");
        builder.Resources.OfType<AzureBicepResource>().Single(r => r.Name == resourceName)
            .Parameters["keyName"].ShouldBe(keyName);
    }

    [Theory(DisplayName = "Only production should be told to call the live TaxBandits host when publishing")]
    [InlineData("Production", "Live", TestDisplayName = "Production")]
    [InlineData("Staging", "Sandbox", TestDisplayName = "Staging")]
    public async Task AppModel_ShouldSetTheTaxBanditsEnvironment_WhenPublishing(string environment, string expected)
    {
        // Arrange
        await using var builder = await BuildPublishModelAsync(environment);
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
        variables["TaxBandits__Environment"].ShouldBe(expected);
    }
}