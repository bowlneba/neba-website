using System.Security.Cryptography;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Encryption;

namespace Neba.TestFactory.Encryption;

/// <summary>
/// The <see cref="BowlerPii"/> encryptor and hasher for tests. The keys are fixed for the test process, so a value
/// sealed or hashed through one context reads back, or matches, through another on the same database.
/// </summary>
internal static class TestBowlerPii
{
    private static readonly string PrivateKey = CreatePrivateKey();

    // Not TestAuthenticatorSecrets' bytes, so a BowlerPii hash never equals an authenticator hash.
    private static readonly byte[] HashKey = [.. Enumerable.Repeat((byte)9, 32)];

    /// <summary>The wrapper every encryptor here uses. Wrap it in <see cref="CountingKeyWrapper"/> to count vault calls.</summary>
    public static IKeyWrapper CreateKeyWrapper() => new LocalKeyWrapper(PrivateKey);

    public static IEncryptor<BowlerPii> CreateEncryptor(IKeyWrapper? keyWrapper = null)
        => new Encryptor<BowlerPii>(keyWrapper ?? CreateKeyWrapper(), NullLogger<Encryptor<BowlerPii>>.Instance);

    /// <summary>An encryptor that fails every wrap and unwrap, as when Key Vault cannot be reached.</summary>
    public static IEncryptor<BowlerPii> CreateUnavailableEncryptor() => CreateEncryptor(new UnavailableKeyWrapper());

    public static IHasher<BowlerPii> CreateHasher() => new Hasher<BowlerPii>(HashKey);

    /// <summary>The stored hash of nine digits, as the import computes it.</summary>
    public static Hashed<BowlerPii> Hash(string digits) => CreateHasher().Hash(digits);

    extension(IServiceCollection services)
    {
        /// <summary>Registers both. Pass <paramref name="encryptor"/> to replace the encryptor.</summary>
        public IServiceCollection AddTestBowlerPii(IEncryptor<BowlerPii>? encryptor = null)
            => services
                .AddSingleton(encryptor ?? CreateEncryptor())
                .AddSingleton(CreateHasher());
    }

    private static string CreatePrivateKey()
    {
        using var rsa = RSA.Create(2048);

        return Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
    }

    private sealed class UnavailableKeyWrapper : IKeyWrapper
    {
        private const string Message = "Key Vault is unavailable (test).";

        public Task<WrappedKey> WrapAsync(byte[] key, CancellationToken ct)
            => Task.FromException<WrappedKey>(new InvalidOperationException(Message));

        public Task<byte[]> UnwrapAsync(string keyVersion, byte[] wrappedKey, CancellationToken ct)
            => Task.FromException<byte[]>(new InvalidOperationException(Message));
    }
}
