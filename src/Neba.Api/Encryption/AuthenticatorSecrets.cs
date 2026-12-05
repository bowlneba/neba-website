namespace Neba.Api.Encryption;

/// <summary>
/// The key for two-factor sign-in: authenticator keys, and the hashes of recovery codes and used codes.
/// </summary>
internal sealed class AuthenticatorSecrets : IEncryptionKey
{
    public static string Name => "AuthenticatorSecrets";
}