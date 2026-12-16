using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

namespace Neba.Api.TaxBandits;

/// <summary>A TIN about to be encrypted. A class, so nothing prints it.</summary>
internal sealed class TinToTokenize(string sequenceId, string tinType, string digits)
{
    public string SequenceId { get; } = sequenceId;

    public string TinType { get; } = tinType;

    public string Digits { get; } = digits;
}

/// <summary>
/// Encrypts TINs for TaxBandits' tokenization: AES-256-GCM with the tag after the ciphertext, the AES key wrapped
/// with TaxBandits' RSA key (OAEP SHA-256). On only when the public key setting is filled.
/// </summary>
internal sealed class TaxBanditsTinTokenizer(IOptions<TaxBanditsSettings> options)
{
    private const int KeyBytes = 32;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;
    private const int MinRsaBits = 2048;

    public bool IsOn => !string.IsNullOrWhiteSpace(options.Value.TinPublicKey);

    public static bool IsUsableKey(string publicKey)
    {
        try
        {
            using var rsa = ImportKey(publicKey);

            return rsa.KeySize >= MinRsaBits;
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            return false;
        }
    }

    public TokenizeRequest Encrypt(IReadOnlyList<TinToTokenize> tins)
    {
        using var rsa = ImportKey(options.Value.TinPublicKey);
        var key = RandomNumberGenerator.GetBytes(KeyBytes);

        try
        {
            using var aes = new AesGcm(key, TagBytes);

            return new TokenizeRequest
            {
                EncryptedKey = Convert.ToBase64String(rsa.Encrypt(key, RSAEncryptionPadding.OaepSHA256)),
                EncryptedTINDetails = [.. tins.Select(tin => Seal(aes, tin))],
            };
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static EncryptedTin Seal(AesGcm aes, TinToTokenize tin)
    {
        var plain = Encoding.ASCII.GetBytes(tin.Digits);
        // A new nonce for every TIN: one must never repeat under a key.
        var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
        var sealedBytes = new byte[plain.Length + TagBytes];

        try
        {
            aes.Encrypt(nonce, plain, sealedBytes.AsSpan(0, plain.Length), sealedBytes.AsSpan(plain.Length));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }

        return new EncryptedTin
        {
            SequenceId = tin.SequenceId,
            TINType = tin.TinType,
            EncryptedTIN = Convert.ToBase64String(sealedBytes),
            Nonce = Convert.ToBase64String(nonce),
        };
    }

    private static RSA ImportKey(string publicKey)
    {
        var der = Convert.FromBase64String(publicKey);
        var rsa = RSA.Create();

        try
        {
            rsa.ImportSubjectPublicKeyInfo(der, out _);

            return rsa;
        }
        catch
        {
            rsa.Dispose();

            throw;
        }
    }
}
