using Aspire.Hosting.Azure;
using Aspire.Hosting.Pipelines;

using Azure.Provisioning;
using Azure.Provisioning.AppContainers;
using Azure.Provisioning.Authorization;
using Azure.Provisioning.Expressions;
using Azure.Provisioning.KeyVault;
using Azure.Provisioning.PostgreSql;
using Azure.Provisioning.Storage;

using Microsoft.Extensions.Hosting;

using Neba.AppHost;

// WithDisplayOrder is experimental in Aspire 17.
#pragma warning disable ASPIRERESOURCETRAITS001

var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions
{
    Args = args,
    DashboardApplicationName = "NEBA Website",
});

// Container App scale values are ints, but Aspire parameters are strings: convert in Bicep.
static BicepValue<int> ToBicepInt(BicepValue<string> value)
    => new(new FunctionCallExpression(new IdentifierExpression("int"), value.Compile()));

var postgres = builder.AddAzurePostgresFlexibleServer("postgres")
    .RunAsContainer(container => container
        .WithContainerName("bowlneba-postgres")
        .WithPgAdmin(pgAdmin => pgAdmin
            .WithContainerName("bowlneba-pgadmin")
            .WithLifetime(ContainerLifetime.Persistent)
            .WithHostPort(19631))
        .WithLifetime(ContainerLifetime.Persistent)
        .WithHostPort(19630)
        .WithDataVolume("bowlneba-pgdata"));

var database = postgres.AddDatabase("bowlneba");

// Runs Neba.Api's EF Core migrations against a dedicated DbContext. Each is a one-shot
// process that exits after applying pending migrations, using the same managed-identity
// Postgres auth as the api - so no DB credentials are needed here or in CD. See
// .github/workflows/cd.yml for how these are triggered as Azure Container App Jobs.
const string migrationServiceDirectory = "../Neba.MigrationService/";

// The vault name parameter every handwritten Bicep template that touches a Key Vault declares.
const string keyVaultNameParameter = "keyVaultName";

var appMigrations = builder.AddDotnetProject(MigrationPipelineStep.AppMigrationsJob, migrationServiceDirectory)
    .WithArgs("app")
    .WithReference(database)
    .WaitFor(database);

var securityMigrations = builder.AddDotnetProject(MigrationPipelineStep.SecurityMigrationsJob, migrationServiceDirectory)
    .WithArgs("security")
    .WithReference(database)
    .WaitFor(database);

var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator(emulator => emulator
        .WithContainerName("bowlneba-storage")
        .WithLifetime(ContainerLifetime.Persistent)
        .WithDataVolume("bowlneba-storage-data")
        .WithBlobPort(19632)
        .WithQueuePort(19633)
        .WithTablePort(19634));

var blobs = storage.AddBlobs("blob");
var tables = storage.AddTables("tables");

var api = builder.AddDotnetProject("api", "../Neba.Api/")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(database)
    .WaitFor(database)
    .WaitForCompletion(appMigrations)
    .WaitForCompletion(securityMigrations)
    .WithReference(blobs)
    .WaitFor(blobs)
    .WithReference(tables)
    .WaitFor(tables)
    // Aspire's default role for a referenced blob resource is Storage Blob Data Contributor,
    // which covers blob CRUD but not Set Container ACL (the call AzureBlobStorageService
    // makes to set a container's public access level) - that needs
    // containers/setacl/action, which only Storage Blob Data Owner grants. Table Data
    // Contributor is included explicitly because WithRoleAssignments replaces every default
    // role Aspire would otherwise assign to "storage" for this project, not just the blob one.
    .WithRoleAssignments(storage, StorageBuiltInRole.StorageBlobDataOwner, StorageBuiltInRole.StorageTableDataContributor)
    .WithUrlForEndpoint("http", callback =>
    {
        callback.DisplayText = "Scalar API";
        callback.Url = "/scalar";
    })
    .WithUrls(context =>
    {
        var endpoint = context.GetEndpoint("http")
            ?? throw new InvalidOperationException("HTTP endpoint not found.");

        context.Urls.Add(new ResourceUrlAnnotation
        {
            Url = $"{endpoint.Url}/background-jobs",
            DisplayText = "Hangfire Dashboard"
        });
    });

#pragma warning disable ASPIREBROWSERLOGS001
var web = builder.AddDotnetProject("web", "../Neba.Website.Server/")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(api)
    .WaitFor(api)
    // Shares the same blob storage account as the api, so both apps can persist Data Protection
    // keys to the same container and decrypt each other's cookie-auth tickets (see
    // AccountConfiguration.cs / SecurityConfiguration.cs) - lets a signed-in Webmaster navigate
    // straight to the api's /background-jobs Hangfire dashboard without a separate token.
    .WithReference(blobs)
    .WaitFor(blobs)
    .WithBrowserLogs();
#pragma warning restore ASPIREBROWSERLOGS001

if (builder.ExecutionContext.IsPublishMode)
{
    builder.AddAzureContainerAppEnvironment("env");

    var workspace = builder.AddAzureLogAnalyticsWorkspace("logs");
    var appInsights = builder.AddAzureApplicationInsights("appinsights")
        .WithLogAnalyticsWorkspace(workspace);

    // Deploy-time values arrive as Aspire parameters: set Parameters__<name> environment
    // variables (CI maps them from the AZURE_* repo vars) or user secrets. A required
    // parameter rejects an empty value.

    // Postgres compute (currently Standard_B1ms/Burstable) comes from parameters so switching
    // tiers - e.g. downgrading during an off-season "dark" period - is a config change, not a
    // code change.
    var postgresSkuName = builder.AddParameter("postgresSkuName");
    var postgresSkuTier = builder.AddParameter("postgresSkuTier");

    postgres.ConfigureInfrastructure(infra =>
    {
        var server = infra.GetProvisionableResources().OfType<PostgreSqlFlexibleServer>().Single();
        server.Sku = new PostgreSqlFlexibleServerSku
        {
            Name = postgresSkuName.AsProvisioningParameter(infra, "postgresSkuName"),
            Tier = new BicepValue<PostgreSqlFlexibleServerSkuTier>(
                ((BicepValue<string>)postgresSkuTier.AsProvisioningParameter(infra, "postgresSkuTier")).Compile())
        };

        // Storage isn't part of the seasonal on/off toggle above, so it's pinned here rather
        // than pulled from a parameter - it can't be scaled down once set, so there's no "dark
        // period" value to switch to/from. 32 GiB / P6 (240 IOPS) / no autogrow.
        server.Storage = new PostgreSqlFlexibleServerStorage
        {
            StorageSizeInGB = 32,
            Tier = PostgreSqlManagedDiskPerformanceTier.P6,
            AutoGrow = StorageAutoGrow.Disabled
        };
    });

    var keyVault = builder.AddAzureKeyVault("keyvault");

    // Secrets Officer for the deploy principal on this vault only. `aspire deploy` writes secrets
    // through ARM and does not need it, so the role and the parameter can go in a later change.
    var deployPrincipalId = builder.AddParameter("deployPrincipalId");

    keyVault.ConfigureInfrastructure(infra =>
    {
        var vault = infra.GetProvisionableResources().OfType<KeyVaultService>().Single();
        var roleAssignment = vault.CreateRoleAssignment(
            KeyVaultBuiltInRole.KeyVaultSecretsOfficer,
            RoleManagementPrincipalType.ServicePrincipal,
            new BicepValue<Guid>(((BicepValue<string>)deployPrincipalId.AsProvisioningParameter(infra, "deployPrincipalId")).Compile()),
            "deploy_pipeline");
        infra.Add(roleAssignment);
    });

    // A second vault for encryption keys of sensitive data (docs/adr/0011). Only api references it:
    // web holds Crypto User and Secrets User on the whole "keyvault" and loads every secret there,
    // so anything in that vault is readable by web. The deploy principal gets no role on it, so it
    // cannot read the hash key or the passphrase back.
    var piiVault = builder.AddAzureKeyVault("piivault");
    piiVault.ConfigureInfrastructure(infra =>
    {
        // Losing the key loses the data, so production cannot purge the vault. Staging must, so
        // that destroy-staging.yml can free the vault name. Azure cannot turn this off again.
        if (builder.Environment.IsProduction())
        {
            infra.GetProvisionableResources().OfType<KeyVaultService>().Single().Properties.EnablePurgeProtection = true;
        }
    });

    // As with "secrets" below, every workflow that deploys (cd, staging, hotfix) must map these.
    // Never change the hash key once hashes are stored: they would no longer match.
    (string SecretName, string ParameterName)[] piiSecrets =
    [
        ("Encryption--Keys--BowlerPii--HashKey", "bowlerPiiHashKey"),
        ("Encryption--Keys--AuthenticatorSecrets--HashKey", "authenticatorHashKey"),
        ("Legacy--SsnPassphrase", "legacySsnPassphrase"),
        // The login that writes to the Software's database. Only api may read it.
        ("Legacy--WriteUsername", "legacyWriteUsername"),
        ("Legacy--WritePassword", "legacyWritePassword"),
        // The website's TaxBandits keys, which send names and SSNs to the IRS check.
        ("TaxBandits--ClientId", "taxBanditsClientId"),
        ("TaxBandits--ClientSecret", "taxBanditsClientSecret"),
        ("TaxBandits--UserToken", "taxBanditsUserToken"),
        ("TaxBandits--ReferenceId", "taxBanditsReferenceId"),
        // Who files the 1099s with TaxBandits.
        ("TaxBandits--PayerBusinessId", "taxBanditsPayerBusinessId"),
        ("TaxBandits--PayerContactFirstName", "taxBanditsPayerContactFirstName"),
        ("TaxBandits--PayerContactLastName", "taxBanditsPayerContactLastName"),
        ("TaxBandits--PayerContactPhone", "taxBanditsPayerContactPhone"),
        ("TaxBandits--PayerContactEmail", "taxBanditsPayerContactEmail"),
    ];

    foreach (var (secretName, parameterName) in piiSecrets)
    {
        piiVault.AddSecret($"{parameterName}Secret", secretName, builder.AddParameter(parameterName, secret: true).Resource);
    }

    // One wrapping key per data boundary (ADR-0011). A key name here is a key in the vault: never change it.
    IResourceBuilder<AzureBicepResource> AddPiiKey(string resourceName, string keyName)
        => builder.AddBicepTemplate(resourceName, "pii-key.bicep")
            .WithParameter(keyVaultNameParameter, piiVault.Resource.NameOutputReference)
            .WithParameter("keyName", keyName);

    var bowlerPiiKey = AddPiiKey("bowlerpiikey", "bowlerpii-key");
    var authenticatorKey = AddPiiKey("authenticatorkey", "authenticator-key");

    // Only piivault is audited: it guards the keys for sensitive data.
    builder.AddBicepTemplate("piivaultaudit", "piivault-audit.bicep")
        .WithParameter(keyVaultNameParameter, piiVault.Resource.NameOutputReference)
        .WithParameter("workspaceId", workspace.Resource.WorkspaceId);

    // App secrets, written to the vault by the deploy (the Key Vault secret names are what the
    // apps read as configuration keys, so they must not change). Each value arrives as a secret
    // parameter - CI maps the GitHub secret of the same purpose to Parameters__<name>. A required
    // parameter rejects an empty value, so a blank secret stops the deploy before it reaches
    // Azure (the API fails startup validation on a blank Discord webhook URL, for example).
    // Every workflow that deploys (cd, staging, hotfix) must map all of these to Parameters__<name>.
    (string SecretName, string ParameterName)[] secrets =
    [
        ("Google--Credentials--PrivateKey", "googlePrivateKey"),
        ("Google--Credentials--PrivateKeyId", "googlePrivateKeyId"),
        ("Google--Credentials--ClientEmail", "googleClientEmail"),
        ("EmailSettings--AppPassword", "emailAppPassword"),
        ("JwtSettings--SigningKey", "jwtSigningKey"),
        ("Legacy--ApiKey", "legacyApiKey"),
        ("Legacy--ConnectionString", "legacyConnectionString"),
        ("Discord--ApiLogsWebhookUrl", "discordApiLogsWebhookUrl"),
        ("Discord--ManualInterventionWebhookUrl", "discordManualInterventionWebhookUrl"),
        ("Discord--NewsWebhookUrl", "discordNewsWebhookUrl"),
    ];

    foreach (var (secretName, parameterName) in secrets)
    {
        // Aspire resource names forbid consecutive hyphens, so the vault secret name is passed
        // separately from the resource name.
        keyVault.AddSecret($"{parameterName}Secret", secretName, builder.AddParameter(parameterName, secret: true).Resource);
    }

    // Aspire's default Storage Account bicep sets AllowBlobPublicAccess to false. That's an
    // account-level gate: even though bowlneba-public is created with PublicAccessType.Blob
    // (AzureBlobStorageService), the account itself refuses anonymous reads until this is
    // true, causing "Public access is not permitted on this storage account" (409
    // PublicAccessNotPermitted) on every request for a public blob (e.g. tournament logos).
    // Individual container-level access is still governed by AzureBlobStorageService - this
    // only lifts the account-level block that would otherwise override it.
    storage.ConfigureInfrastructure(infra =>
    {
        var account = infra.GetProvisionableResources().OfType<StorageAccount>().Single();
        account.AllowBlobPublicAccess = true;
    });

    // RSA key that wraps (encrypts) the shared Data Protection key ring both apps persist to
    // Blob Storage - see StorageConfiguration.AddSharedDataProtection /
    // InfrastructureConfiguration.AddSharedDataProtection. No typed Aspire/Azure.Provisioning
    // resource exists for Key Vault keys (only secrets), so - same as maps.bicep below - this
    // is a handwritten Bicep template.
    var dataProtectionKey = builder.AddBicepTemplate("dataprotectionkey", "dataprotectionkey.bicep")
        .WithParameter(keyVaultNameParameter, keyVault.Resource.NameOutputReference);

    // The api's identity, declared so maps.bicep can grant it a role. It keeps the name Aspire gives the identity it
    // would otherwise create, so the deploy must not replace it.
    var apiIdentity = builder.AddAzureUserAssignedIdentity("api-identity");

    api
        .WithAzureUserAssignedIdentity(apiIdentity)
        .WithReference(appInsights)
        .WithReference(keyVault)
        .WithRoleAssignments(keyVault, KeyVaultBuiltInRole.KeyVaultSecretsUser, KeyVaultBuiltInRole.KeyVaultCryptoUser)
        .WithEnvironment("DataProtection__KeyVaultKeyUri", dataProtectionKey.GetOutput("keyUri"))
        .WithReference(piiVault)
        // Crypto Service Encryption User reads, wraps and unwraps; Crypto User could also change keys.
        .WithRoleAssignments(piiVault, KeyVaultBuiltInRole.KeyVaultSecretsUser, KeyVaultBuiltInRole.KeyVaultCryptoServiceEncryptionUser)
        .WithEnvironment("Encryption__Keys__BowlerPii__KeyVaultKeyUri", bowlerPiiKey.GetOutput("keyUriWithVersion"))
        .WithEnvironment(
            "Encryption__Keys__AuthenticatorSecrets__KeyVaultKeyUri", authenticatorKey.GetOutput("keyUriWithVersion"))
        // Staging holds the sandbox keys, so only production calls the live host.
        .WithEnvironment("TaxBandits__Environment", builder.Environment.IsProduction() ? "Live" : "Sandbox");

    // TaxBandits' public key, not a secret. A plain value because a secret parameter refuses a blank one, and blank
    // means tokenization is off.
    var tinPublicKey = builder.Configuration["TaxBandits:TinPublicKey"];

    if (!string.IsNullOrWhiteSpace(tinPublicKey))
    {
        api.WithEnvironment("TaxBandits__TinPublicKey", tinPublicKey);
    }

    // No Aspire.Hosting.Azure.Maps / Azure.Provisioning.Maps package exists, so the Maps
    // account is provisioned via a handwritten Bicep template. The website uses the subscription
    // key (via Key Vault, issues #28 and #115); the api uses its managed identity and a role on the account.
    var maps = builder.AddBicepTemplate("maps", "maps.bicep")
        .WithParameter(keyVaultNameParameter, keyVault.Resource.NameOutputReference)
        .WithParameter("apiPrincipalId", apiIdentity.Resource.PrincipalId);

    api.WithEnvironment("AzureMaps__AccountId", maps.GetOutput("mapsAccountUniqueId"));

    web
        .WithReference(appInsights)
        .WithReference(keyVault)
        .WithRoleAssignments(keyVault, KeyVaultBuiltInRole.KeyVaultSecretsUser, KeyVaultBuiltInRole.KeyVaultCryptoUser)
        .WithEnvironment("AzureMaps__AccountId", maps.GetOutput("mapsAccountUniqueId"))
        .WithEnvironment("DataProtection__KeyVaultKeyUri", dataProtectionKey.GetOutput("keyUri"));

    // Replica scaling (currently 1/10/50) comes from parameters so adjusting capacity - e.g.
    // scaling to zero during an off-season "dark" period - is a config change, not a code change.
    var minReplicas = builder.AddParameter("minReplicas");
    var maxReplicas = builder.AddParameter("maxReplicas");
    var concurrentRequests = builder.AddParameter("concurrentRequests");

    Action<AzureResourceInfrastructure, ContainerApp> configureScale = (infrastructure, app) =>
    {
        app.Template.Scale.MinReplicas = ToBicepInt(minReplicas.AsProvisioningParameter(infrastructure, "minReplicas"));
        app.Template.Scale.MaxReplicas = ToBicepInt(maxReplicas.AsProvisioningParameter(infrastructure, "maxReplicas"));
        app.Template.Scale.Rules.Add(new ContainerAppScaleRule
        {
            Name = "http-concurrency",
            Http = new ContainerAppHttpScaleRule
            {
                Metadata = { ["concurrentRequests"] = concurrentRequests.AsProvisioningParameter(infrastructure, "concurrentRequests") }
            }
        });
    };

    // Custom domain + managed certificate binding, codified so it survives every future
    // deploy (previously these were only bound by hand in the Portal, and a fresh
    // provision wiped them out - see issue #116). Certificate name parameters start empty:
    // the first deploy after adding a new domain binds the hostname only (BindingType
    // Disabled, no cert), which is enough for Azure to validate the DNS records. Once
    // validated, provision a free managed certificate for that hostname via the Portal and
    // feed its name back in via the certificate-name parameter (AZURE_*_CERTIFICATE_NAME repo var) - that permanently
    // binds it (BindingType SniEnabled) from then on.
    //
    // The web and api domains are required: a blank value fails the deploy, so a renamed or empty
    // repo variable cannot ship the apps without their hostnames. An environment with no DNS
    // (staging) sets CustomDomains__AllowNone=true to deploy without binding any hostname.
    // CustomDomainBinding reads configuration (Parameters__<name> or user secrets) only, not a
    // value that Aspire prompts for or keeps in deploy state.
    var webDomain = CustomDomainBinding.AddRequired(builder, "webCustomDomain", "webCertificateName");
    var apiDomain = CustomDomainBinding.AddRequired(builder, "apiCustomDomain", "apiCertificateName");

    // Optional second hostname on the web app (www.<apex>). The app redirects www to the apex,
    // so www must reach the container app over HTTPS, which needs its own binding and managed
    // certificate. Same two-step flow as above; leave Parameters__webWwwCustomDomain unset to skip.
    var webWwwDomain = CustomDomainBinding.AddIfConfigured(builder, "webWwwCustomDomain", "webWwwCertificateName");

    api.PublishAsAzureContainerApp(configureScale + ((_, app) => apiDomain?.ApplyTo(app)));
    web.PublishAsAzureContainerApp(configureScale + ((_, app) =>
    {
        // A Blazor circuit lives on one copy of the site. Without this, a reconnecting visitor can reach a copy that
        // does not know them as soon as a second copy starts.
        app.Configuration.Ingress.StickySessionsAffinity = StickySessionAffinity.Sticky;

        webDomain?.ApplyTo(app);
        webWwwDomain?.ApplyTo(app);
    }));

    // Manually-triggered jobs, not started by the deploy itself - the run-migrations step below
    // starts them.
    appMigrations.PublishAsAzureContainerAppJob();
    securityMigrations.PublishAsAzureContainerAppJob();

    // Starts both jobs and waits for them, after their images are deployed and before api or
    // web deploy, so the schema is migrated before new code takes traffic. The step exists only
    // when Migrations__Run=true (CD sets it; publish, hotfix and one-app runs do not), because
    // it depends on deploy steps that Aspire creates late and that a publish never has. Aspire
    // checks these names before it runs anything, so a wrong name fails the deploy at the start.
    if (string.Equals(builder.Configuration["Migrations:Run"], "true", StringComparison.OrdinalIgnoreCase))
    {
        // Keep the step names in step with Aspire: re-check them whenever Aspire.Hosting.AppHost
        // is upgraded.
        string[] appAndDeploySteps = ["provision-api-containerapp", "provision-web-containerapp", WellKnownPipelineSteps.Deploy];

        builder.Pipeline.AddStep(
            MigrationPipelineStep.StepName,
            MigrationPipelineStep.RunAsync,
            dependsOn: MigrationPipelineStep.JobDeployStepNames,
            requiredBy: appAndDeploySteps);
    }
}
else
{
    var mailpit = builder.AddMailPit("mailpit")
        .WithDisplayOrder(-10);

    api
        .WithReference(mailpit)
        .WaitFor(mailpit);
}

// Dashboard order, highest first: the apps you open, then migrations, then backing services.
// Resources without a value (pgAdmin, blob and table children) sort after these by type and name.
web.WithDisplayOrder(50);
api.WithDisplayOrder(40);
appMigrations.WithDisplayOrder(30);
securityMigrations.WithDisplayOrder(20);
postgres.WithDisplayOrder(10);
storage.WithDisplayOrder(10);

await builder.Build().RunAsync();