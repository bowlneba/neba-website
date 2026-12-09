using System.Security.Cryptography;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyDecryptorTests
{
    // The samples came from the old code (see LegacySsnSamples).
    [Theory(DisplayName = "A sample made by the old code on .NET Framework should decrypt")]
    [InlineData(LegacySsnSamples.NineDigits, LegacySsnSamples.NineDigitsPlaintext, TestDisplayName = "Nine digits")]
    [InlineData(LegacySsnSamples.Dashes, LegacySsnSamples.DashesPlaintext, TestDisplayName = "Dashes")]
    [InlineData(LegacySsnSamples.OtherDigits, LegacySsnSamples.OtherDigitsPlaintext, TestDisplayName = "Other digits")]
    [InlineData(LegacySsnSamples.Spaces, LegacySsnSamples.SpacesPlaintext, TestDisplayName = "Spaces")]
    [InlineData(LegacySsnSamples.LongerThanOneBlock, LegacySsnSamples.LongerThanOneBlockPlaintext, TestDisplayName = "Longer than one block")]
    public void Decrypt_ShouldReturnPlaintext_WhenSampleCameFromTheOldCode(string cipherText, string expected)
    {
        // Arrange
        var sut = LegacySsnSamples.CreateDecryptor();

        // Act
        var result = sut.Decrypt(cipherText);

        // Assert
        result.ShouldBe(expected);
    }

    // Nothing authenticates a legacy value, so another passphrase could give garbage instead. This
    // passphrase and sample are fixed, and give bad padding every time.
    [Fact(DisplayName = "A wrong passphrase should throw for this sample")]
    public void Decrypt_ShouldThrow_WhenPassphraseIsWrong()
    {
        // Arrange
        var sut = LegacySsnSamples.CreateDecryptor("not-the-passphrase");

        // Act
        var act = () => sut.Decrypt(LegacySsnSamples.NineDigits);

        // Assert
        act.ShouldThrow<CryptographicException>();
    }

    [Fact(DisplayName = "Empty input should give empty output")]
    public void Decrypt_ShouldReturnEmpty_WhenInputIsEmpty()
    {
        // Arrange
        var sut = LegacySsnSamples.CreateDecryptor();

        // Act
        var result = sut.Decrypt(string.Empty);

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A value too short to hold a salt, IV and ciphertext should throw")]
    public void Decrypt_ShouldThrow_WhenValueIsTooShort()
    {
        // Arrange
        var sut = LegacySsnSamples.CreateDecryptor();
        var value = Convert.ToBase64String(new byte[32]);

        // Act
        var act = () => sut.Decrypt(value);

        // Assert
        act.ShouldThrow<CryptographicException>();
    }

    [Fact(DisplayName = "A value that is not Base64 should throw")]
    public void Decrypt_ShouldThrow_WhenValueIsNotBase64()
    {
        // Arrange
        var sut = LegacySsnSamples.CreateDecryptor();

        // Act
        var act = () => sut.Decrypt("900-12-3456!");

        // Assert
        act.ShouldThrow<FormatException>();
    }
}