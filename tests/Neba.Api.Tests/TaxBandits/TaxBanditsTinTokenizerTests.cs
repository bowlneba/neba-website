using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.Options;

using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxBandits;

namespace Neba.Api.Tests.TaxBandits;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxBanditsTinTokenizerTests
{
    private const string Digits = "523456789";

    private static TaxBanditsTinTokenizer Tokenizer(string publicKey)
        => new(Options.Create(TaxBanditsSettingsFactory.Create(tinPublicKey: publicKey)));

    [Fact(DisplayName = "The tokenizer should be off without a public key")]
    public void IsOn_ShouldBeFalse_WithoutAKey()
    {
        // Arrange & Act
        var tokenizer = Tokenizer(string.Empty);

        // Assert
        tokenizer.IsOn.ShouldBeFalse();
    }

    [Fact(DisplayName = "The tokenizer's output should decrypt with the private key")]
    public void Encrypt_ShouldRoundTrip()
    {
        // Arrange
        using var rsa = RSA.Create(2048);
        var tokenizer = Tokenizer(Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo()));

        // Act
        var request = tokenizer.Encrypt([new TinToTokenize("one", "SSN", Digits)]);

        // Assert
        var tin = request.EncryptedTINDetails.ShouldHaveSingleItem();
        var key = rsa.Decrypt(Convert.FromBase64String(request.EncryptedKey), RSAEncryptionPadding.OaepSHA256);
        var nonce = Convert.FromBase64String(tin.Nonce);
        nonce.Length.ShouldBe(12);
        var sealedBytes = Convert.FromBase64String(tin.EncryptedTIN);
        var plain = new byte[sealedBytes.Length - 16];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, sealedBytes.AsSpan(0, plain.Length), sealedBytes.AsSpan(plain.Length), plain);
        Encoding.ASCII.GetString(plain).ShouldBe(Digits);
        JsonSerializer.Serialize(request).ShouldNotContain(Digits);
    }
}
