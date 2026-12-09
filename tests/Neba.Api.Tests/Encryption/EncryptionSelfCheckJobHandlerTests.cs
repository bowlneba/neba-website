using System.Collections.Concurrent;

using ErrorOr;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Encryption;

[UnitTest]
[Component("Encryption")]
public sealed class EncryptionSelfCheckJobHandlerTests
{
    private static EncryptionSelfCheckJobHandler CreateSut(
        IEncryptor<BowlerPii>? bowlerPii = null,
        IEncryptor<AuthenticatorSecrets>? authenticator = null,
        FakeLogger<EncryptionSelfCheckJobHandler>? logger = null)
        => new(
            bowlerPii ?? TestBowlerPii.CreateEncryptor(),
            TestBowlerPii.CreateHasher(),
            authenticator ?? TestAuthenticatorSecrets.CreateEncryptor(),
            TestAuthenticatorSecrets.CreateHasher(),
            logger ?? new FakeLogger<EncryptionSelfCheckJobHandler>());

    [Fact(DisplayName = "ExecuteAsync should pass and log a pass for each key when every key works")]
    public async Task ExecuteAsync_ShouldLogPassPerKey_WhenKeysWork()
    {
        // Arrange
        var logger = new FakeLogger<EncryptionSelfCheckJobHandler>();
        var sut = CreateSut(logger: logger);

        // Act
        await sut.ExecuteAsync(new EncryptionSelfCheckJob(), TestContext.Current.CancellationToken);

        // Assert
        var records = logger.Collector.GetSnapshot();
        records.Count.ShouldBe(2);
        records.ShouldAllBe(r => r.Level == LogLevel.Information);
        records.ShouldContain(r => r.Message.Contains(BowlerPii.Name, StringComparison.Ordinal));
        records.ShouldContain(r => r.Message.Contains(AuthenticatorSecrets.Name, StringComparison.Ordinal));
    }

    [Fact(DisplayName = "ExecuteAsync should log a failing key by name, still check the others, then throw")]
    public async Task ExecuteAsync_ShouldCheckAllThenThrow_WhenOneKeyFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var logger = new FakeLogger<EncryptionSelfCheckJobHandler>();
        var failing = new RecordingEncryptor<BowlerPii>(TestBowlerPii.CreateUnavailableEncryptor());
        var working = new RecordingEncryptor<AuthenticatorSecrets>(TestAuthenticatorSecrets.CreateEncryptor());
        var sut = CreateSut(failing, working, logger);

        // Act
        var act = () => sut.ExecuteAsync(new EncryptionSelfCheckJob(), ct);

        // Assert
        await act.ShouldThrowAsync<InvalidOperationException>();
        var records = logger.Collector.GetSnapshot();
        records.ShouldContain(r => r.Level == LogLevel.Error && r.Message.Contains(BowlerPii.Name, StringComparison.Ordinal));
        records.ShouldContain(r => r.Level == LogLevel.Information && r.Message.Contains(AuthenticatorSecrets.Name, StringComparison.Ordinal));
        working.Plaintexts.ShouldNotBeEmpty();

        IReadOnlyCollection<string> madeUp = [.. failing.Plaintexts, .. working.Plaintexts];
        foreach (var record in records)
        {
            foreach (var value in madeUp)
            {
                record.Message.ShouldNotContain(value);
                (record.Exception?.ToString() ?? string.Empty).ShouldNotContain(value);
            }
        }
    }

    [Fact(DisplayName = "The handler should take an encryptor and a hasher for every encryption key the API defines")]
    public void Constructor_ShouldCoverEveryKey()
    {
        // Arrange
        var keys = typeof(BowlerPii).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false } && typeof(IEncryptionKey).IsAssignableFrom(t))
            .ToList();

        // Act
        var parameterTypes = typeof(EncryptionSelfCheckJobHandler).GetConstructors().Single()
            .GetParameters()
            .Select(p => p.ParameterType)
            .ToHashSet();

        // Assert
        keys.ShouldNotBeEmpty();
        foreach (var key in keys)
        {
            parameterTypes.ShouldContain(typeof(IEncryptor<>).MakeGenericType(key));
            parameterTypes.ShouldContain(typeof(IHasher<>).MakeGenericType(key));
        }
    }

    [Fact(DisplayName = "The made-up value should not look like an SSN")]
    public async Task ExecuteAsync_ShouldNotUseSsnShapedValue()
    {
        // Arrange
        var bowlerPii = new RecordingEncryptor<BowlerPii>(TestBowlerPii.CreateEncryptor());
        var authenticator = new RecordingEncryptor<AuthenticatorSecrets>(TestAuthenticatorSecrets.CreateEncryptor());
        var sut = CreateSut(bowlerPii, authenticator);

        // Act
        await sut.ExecuteAsync(new EncryptionSelfCheckJob(), TestContext.Current.CancellationToken);

        // Assert
        IReadOnlyCollection<string> madeUp = [.. bowlerPii.Plaintexts, .. authenticator.Plaintexts];
        madeUp.ShouldNotBeEmpty();
        madeUp.ShouldAllBe(value => value.StartsWith("self-check-", StringComparison.Ordinal));
    }

    private sealed class RecordingEncryptor<TKey>(IEncryptor<TKey> inner) : IEncryptor<TKey>
        where TKey : IEncryptionKey
    {
        public ConcurrentBag<string> Plaintexts { get; } = [];

        public Task<Encrypted<TKey>> EncryptAsync(string plaintext, CancellationToken ct)
        {
            Plaintexts.Add(plaintext);

            return inner.EncryptAsync(plaintext, ct);
        }

        public Task<string> DecryptAsync(Encrypted<TKey> value, CancellationToken ct)
            => inner.DecryptAsync(value, ct);

        public Task<ErrorOr<string>> DecryptFromClientAsync(string wireValue, CancellationToken ct)
            => inner.DecryptFromClientAsync(wireValue, ct);
    }
}
