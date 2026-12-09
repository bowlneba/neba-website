using System.Security.Cryptography;
using System.Text;

using Hangfire;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Neba.Api.BackgroundJobs;
using Neba.Api.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Encryption;

[IntegrationTest]
[Component("Encryption")]
public sealed class EncryptionConfigurationTests
{
    private const string Section = "Encryption:Keys:BowlerPii";
    private const string AuthenticatorSection = "Encryption:Keys:AuthenticatorSecrets";
    private const string KeyUri = "https://vault.example/keys/bowlerpii-key/0123456789abcdef0123456789abcdef";

    private static readonly string HashKey = Convert.ToBase64String(new byte[32]);

    [Fact(DisplayName = "UseEncryptionSelfCheckJob should register the self-check as a recurring job that never fires on its own")]
    public void UseEncryptionSelfCheckJob_ShouldRegisterNeverFiring()
    {
        // Arrange
        var schedulerMock = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        schedulerMock
            .Setup(s => s.AddOrUpdateRecurring("encryption-self-check", It.IsAny<EncryptionSelfCheckJob>(), Cron.Never()))
            .Verifiable();

        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddSingleton(schedulerMock.Object);
        var app = builder.Build();

        // Act
        app.UseEncryptionSelfCheckJob();

        // Assert
        schedulerMock.VerifyAll();
    }

    private static string PrivateKey()
    {
        using var rsa = RSA.Create(2048);

        return Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
    }

    private static WebApplication Build(string environment, Dictionary<string, string?> settings)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(settings);
        builder.WebHost.UseTestServer();
        builder.AddEncryption();

        return builder.Build();
    }

    // The app is stopped, never disposed (docs/learnings/testing.md).
    private static async Task<OptionsValidationException?> StartAsync(string environment, Dictionary<string, string?> settings)
    {
        var app = Build(environment, settings);
        var exception = await Record.ExceptionAsync(() => app.StartAsync(TestContext.Current.CancellationToken));
        await app.StopAsync(TestContext.Current.CancellationToken);

        return exception?.ShouldBeOfType<OptionsValidationException>();
    }

    private static Dictionary<string, string?> ProductionSettings() => WithAuthenticatorKey(new()
    {
        [$"{Section}:KeyVaultKeyUri"] = KeyUri,
        [$"{Section}:HashKey"] = HashKey
    });

    // A good second key, so a test that spoils the BowlerPii settings fails for that reason alone.
    private static Dictionary<string, string?> WithAuthenticatorKey(Dictionary<string, string?> settings)
    {
        settings[$"{AuthenticatorSection}:KeyVaultKeyUri"] = KeyUri;
        settings[$"{AuthenticatorSection}:HashKey"] = HashKey;

        return settings;
    }

    [Theory(DisplayName = "Startup should succeed outside Development with a Key Vault URI and hash key")]
    [InlineData("Production", TestDisplayName = "Production")]
    [InlineData("Staging", TestDisplayName = "Staging")]
    public async Task Start_ShouldSucceed_WhenSettingsAreComplete(string environment)
    {
        // Arrange
        var settings = ProductionSettings();

        // Act
        var failure = await StartAsync(environment, settings);

        // Assert
        failure.ShouldBeNull();
    }

    [Theory(DisplayName = "Startup should fail outside Development when a setting is missing")]
    [InlineData("KeyVaultKeyUri", TestDisplayName = "Key Vault key URI")]
    [InlineData("HashKey", TestDisplayName = "Hash key")]
    public async Task Start_ShouldFail_WhenASettingIsMissing(string setting)
    {
        // Arrange
        var settings = ProductionSettings();
        settings.Remove($"{Section}:{setting}");

        // Act
        var failure = await StartAsync("Production", settings);

        // Assert
        failure.ShouldNotBeNull();
        failure.Message.ShouldContain($"{Section}:{setting}");
    }

    [Theory(DisplayName = "Startup should fail when an authenticator secrets setting is missing or unusable")]
    [InlineData("KeyVaultKeyUri", "", TestDisplayName = "Blank key URI")]
    [InlineData("HashKey", "", TestDisplayName = "Blank hash key")]
    [InlineData("KeyVaultKeyUri", "https://vault.example/keys/k", TestDisplayName = "Key URI without a version")]
    [InlineData("HashKey", "c2hvcnQ=", TestDisplayName = "Short hash key")]
    public async Task Start_ShouldFail_WhenAnAuthenticatorSettingIsBad(string setting, string value)
    {
        // Arrange
        var settings = ProductionSettings();
        settings[$"{AuthenticatorSection}:{setting}"] = value;

        // Act
        var failure = await StartAsync("Production", settings);

        // Assert
        failure.ShouldNotBeNull();
        failure.Message.ShouldContain($"{AuthenticatorSection}:{setting}");
    }

    [Fact(DisplayName = "Startup should fail outside Development when a local private key is set")]
    public async Task Start_ShouldFail_WhenALocalKeyIsSetOutsideDevelopment()
    {
        // Arrange
        var privateKey = PrivateKey();
        var settings = ProductionSettings();
        settings[$"{Section}:LocalPrivateKey"] = privateKey;

        // Act
        var failure = await StartAsync("Production", settings);

        // Assert
        failure.ShouldNotBeNull();
        failure.Message.ShouldContain($"{Section}:LocalPrivateKey");
        failure.Message.ShouldNotContain(privateKey);
    }

    [Theory(DisplayName = "Startup should fail when a setting cannot be used")]
    [InlineData("Production", "HashKey", "c2hvcnQ=", TestDisplayName = "Short hash key")]
    [InlineData("Production", "HashKey", "not base64!", TestDisplayName = "Hash key is not Base64")]
    [InlineData("Production", "KeyVaultKeyUri", "https://vault.example/keys/k", TestDisplayName = "Key URI without a version")]
    [InlineData("Development", "KeyVaultKeyUri", "https://vault.example/keys/k", TestDisplayName = "Bad key URI in Development")]
    public async Task Start_ShouldFail_WhenASettingIsInvalid(string environment, string setting, string value)
    {
        // Arrange
        var settings = ProductionSettings();
        settings[$"{Section}:{setting}"] = value;

        // Act
        var failure = await StartAsync(environment, settings);

        // Assert
        failure.ShouldNotBeNull();
        failure.Message.ShouldContain($"{Section}:{setting}");
        failure.Message.ShouldNotContain(value);
    }

    [Fact(DisplayName = "Startup should fail in Development with neither a local key nor a Key Vault URI")]
    public async Task Start_ShouldFail_WhenDevelopmentHasNoKey()
    {
        // Arrange
        var settings = WithAuthenticatorKey(new() { [$"{Section}:HashKey"] = HashKey });

        // Act
        var failure = await StartAsync("Development", settings);

        // Assert
        failure.ShouldNotBeNull();
        failure.Message.ShouldContain($"{Section}:LocalPrivateKey");
    }

    [Fact(DisplayName = "Startup should succeed in Development with a Key Vault URI and no local key")]
    public async Task Start_ShouldSucceed_WhenDevelopmentUsesKeyVault()
    {
        // Arrange
        var settings = ProductionSettings();

        // Act
        var failure = await StartAsync("Development", settings);

        // Assert
        failure.ShouldBeNull();
    }

    [Theory(DisplayName = "Startup should fail in Development when the local key cannot be read")]
    [InlineData("not base64!", TestDisplayName = "Not Base64")]
    [InlineData("bm90IGEga2V5", TestDisplayName = "Base64 but not PKCS#8")]
    public async Task Start_ShouldFail_WhenDevelopmentLocalKeyIsMalformed(string privateKey)
    {
        // Arrange
        var settings = WithAuthenticatorKey(new()
        {
            [$"{Section}:HashKey"] = HashKey,
            [$"{Section}:LocalPrivateKey"] = privateKey
        });

        // Act
        var failure = await StartAsync("Development", settings);

        // Assert
        failure.ShouldNotBeNull();
        failure.Message.ShouldContain($"{Section}:LocalPrivateKey");
        failure.Message.ShouldNotContain(privateKey);
    }

    [Fact(DisplayName = "A Key Vault URI should build the Key Vault encryptor without calling Azure")]
    public async Task AddEncryption_ShouldResolveServices_WhenKeyVaultUriIsSet()
    {
        // Arrange
        var app = Build("Production", ProductionSettings());

        // A "local" version is refused by the Key Vault wrapper before any call to Azure; the local
        // wrapper would try to decrypt it instead.
        var value = new Envelope(LocalKeyWrapper.KeyVersion, new byte[256], new byte[12], new byte[16], new byte[9])
            .Encode();

        // Act
        var encryptor = app.Services.GetRequiredService<IEncryptor<BowlerPii>>();
        var hasher = app.Services.GetRequiredService<IHasher<BowlerPii>>();
        var exception = await Record.ExceptionAsync(
            () => encryptor.DecryptAsync(new Encrypted<BowlerPii>(value), TestContext.Current.CancellationToken));

        // Assert
        exception.ShouldBeOfType<CryptographicException>().Message.ShouldBe("Unknown key version.");
        hasher.ShouldNotBeNull();
        await app.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "The hasher should use the configured hash key")]
    public Task AddEncryption_ShouldHashWithTheConfiguredKey_WhenHashKeyIsSet()
    {
        // Arrange
        var hashKey = RandomNumberGenerator.GetBytes(32);
        var settings = ProductionSettings();
        settings[$"{Section}:HashKey"] = Convert.ToBase64String(hashKey);
        var app = Build("Production", settings);
        var ssn = SsnFactory.Create();

        // Act
        var hash = app.Services.GetRequiredService<IHasher<BowlerPii>>().Hash(ssn);

        // Assert
        hash.Value.ShouldBe(Convert.ToBase64String(HMACSHA256.HashData(hashKey, Encoding.UTF8.GetBytes(ssn))));
        return app.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Both keys should resolve their own encryptor and hasher")]
    public Task AddEncryption_ShouldResolveBothKeys_WhenSettingsAreComplete()
    {
        // Arrange
        var app = Build("Production", ProductionSettings());

        // Act
        var encryptor = app.Services.GetRequiredService<IEncryptor<AuthenticatorSecrets>>();
        var hasher = app.Services.GetRequiredService<IHasher<AuthenticatorSecrets>>();

        // Assert
        encryptor.ShouldNotBeNull();
        hasher.ShouldNotBeNull();
        app.Services.GetRequiredService<IEncryptor<BowlerPii>>().ShouldNotBeNull();
        return app.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "The local settings committed in the repo should load and work")]
    public async Task AddEncryption_ShouldRoundTrip_WithTheRepoDevelopmentSettings()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddJsonFile(RepoFiles.DevelopmentSettings, optional: false);
        builder.WebHost.UseTestServer();
        builder.AddEncryption();
        var app = builder.Build();
        await app.StartAsync(ct);
        var encryptor = app.Services.GetRequiredService<IEncryptor<BowlerPii>>();

        var ssn = SsnFactory.Create();

        // Act
        var encrypted = await encryptor.EncryptAsync(ssn, ct);
        var decrypted = await encryptor.DecryptAsync(encrypted, ct);
        var hash = app.Services.GetRequiredService<IHasher<BowlerPii>>().Hash(ssn);
        var authenticatorEncryptor = app.Services.GetRequiredService<IEncryptor<AuthenticatorSecrets>>();
        var authenticatorDecrypted = await authenticatorEncryptor.DecryptAsync(
            await authenticatorEncryptor.EncryptAsync(ssn, ct), ct);
        var authenticatorHash = app.Services.GetRequiredService<IHasher<AuthenticatorSecrets>>().Hash(ssn);

        // Assert
        decrypted.ShouldBe(ssn);
        Envelope.Decode(encrypted.Value).KeyVersion.ShouldBe(LocalKeyWrapper.KeyVersion);
        hash.Value.ShouldNotBeNullOrWhiteSpace();
        authenticatorDecrypted.ShouldBe(ssn);
        // Each key has its own hash key, so one value hashes differently under each.
        authenticatorHash.Value.ShouldNotBe(hash.Value);
        await app.StopAsync(ct);
    }
}