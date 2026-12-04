using System.Security.Cryptography;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Encryption;

namespace Neba.TestFactory.Security;

/// <summary>
/// The <see cref="AuthenticatorSecrets"/> encryptor and hasher for tests. The keys are fixed for the test
/// process, so a value sealed or hashed through one container reads back through another on the same database.
/// </summary>
internal static class TestAuthenticatorSecrets
{
    private static readonly string PrivateKey = CreatePrivateKey();
    private static readonly byte[] HashKey = [.. Enumerable.Repeat((byte)7, 32)];

    public static IEncryptor<AuthenticatorSecrets> CreateEncryptor()
        => CreateEncryptor(new LocalKeyWrapper(PrivateKey));

    /// <summary>An encryptor that fails every wrap and unwrap, as when Key Vault cannot be reached.</summary>
    public static IEncryptor<AuthenticatorSecrets> CreateUnavailableEncryptor()
        => CreateEncryptor(new UnavailableKeyWrapper());

    public static IHasher<AuthenticatorSecrets> CreateHasher()
        => new Hasher<AuthenticatorSecrets>(HashKey);

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers both. Call again with <paramref name="encryptor"/> to replace the encryptor: the last
        /// registration wins.
        /// </summary>
        public IServiceCollection AddTestAuthenticatorSecrets(IEncryptor<AuthenticatorSecrets>? encryptor = null)
            => services
                .AddSingleton(encryptor ?? CreateEncryptor())
                .AddSingleton(CreateHasher());
    }

    private static Encryptor<AuthenticatorSecrets> CreateEncryptor(IKeyWrapper keyWrapper)
        => new(keyWrapper, NullLogger<Encryptor<AuthenticatorSecrets>>.Instance);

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