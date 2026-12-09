using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

using Neba.Api.Legacy;

namespace Neba.TestFactory.Legacy;

/// <summary>
/// Legacy (Software) SSN values for tests. The passphrase and every SSN are made up; the real passphrase never goes
/// in the repo.
/// </summary>
internal static class LegacySsnSamples
{
    public const string FakePassphrase = "fake-legacy-passphrase-for-tests";

    // Made by the Software's Encrypt code in LINQPad 5 on .NET Framework 4.8.9363.0, with the fake passphrase above
    // and made-up SSNs. Do not replace them with output from Encrypt below: that would only test the decryptor
    // against itself.
    public const string NineDigits = "2Rm1YVVEhWqEp24DJPOrjxYo0ic5GuWmtn4VWRLwClRLSwTstCRifzT2qXnsfxIh";
    public const string NineDigitsPlaintext = "900123456";
    public const string Dashes = "D2TMFxn4jVylfBAG40STSYQMjKYc3frJx+0My3nxn5kvBet367H3ZSxFsDrC5KmQ";
    public const string DashesPlaintext = "900-12-3456";
    public const string OtherDigits = "qkHKD2Z88hY1kF8woMT+J/YtgLAnHrsZqUT0bxG87/FjYEpEmfELCTJuX+jGQFVa";
    public const string OtherDigitsPlaintext = "987654321";
    public const string Spaces = "XWOVIkH2Ruh4pCv+cwKH4KeDN/Sv2Aqh5krVA34mzFIDuoY86k9t3rGOUE8z7IGa";
    public const string SpacesPlaintext = "900 12 3456";
    public const string LongerThanOneBlock = "9vaBaNm9D1GShGzEw+B7EunA/cCEyIInv2bR+3kf4zq7h4Zt33PKrpglitQasGCJ0w6VNiEo/IIjIyhv6ExQqo8cZjp5GqJm8zFCbvfQ4nE=";
    public const string LongerThanOneBlockPlaintext = "made-up value longer than one AES block";

    public static LegacyDecryptor CreateDecryptor(string passphrase = FakePassphrase)
        => new(Options.Create(new LegacySettings { SsnPassphrase = passphrase }));

    /// <summary>
    /// A test-only copy of the Software's Encrypt: Base64 of a 16-byte salt, a 16-byte IV and AES-128-CBC ciphertext,
    /// keyed by PBKDF2 (SHA-1, 1,000 iterations). For values the old-code samples do not cover (8 or 10 digits,
    /// letters). The salt and IV are random, so the output differs on every call.
    /// </summary>
    public static string Encrypt(string plaintext, string passphrase = FakePassphrase)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var iv = RandomNumberGenerator.GetBytes(16);

#pragma warning disable CA5379, CA5387, S4790, S5344 // The Software's weak key derivation, copied on purpose
        var key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(passphrase), salt, 1000, HashAlgorithmName.SHA1, 16);
#pragma warning restore CA5379, CA5387, S4790, S5344

        using var aes = Aes.Create();
        aes.Key = key;

#pragma warning disable CA5401, S5542 // CBC without authentication is the legacy format
        var cipher = aes.EncryptCbc(Encoding.UTF8.GetBytes(plaintext), iv, PaddingMode.PKCS7);
#pragma warning restore CA5401, S5542

        return Convert.ToBase64String([.. salt, .. iv, .. cipher]);
    }
}
