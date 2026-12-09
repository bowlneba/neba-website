using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Discord;
using Neba.TestFactory.Encryption;

namespace Neba.Api.Tests.Encryption;

/// <summary>Proves text that leaves a class (logs, alerts, problems, exceptions) holds no form of an SSN.</summary>
internal static class SsnLeakAssertions
{
    /// <summary>The nine digits, the dashed and spaced forms, the Base64 hash, and every ciphertext given.</summary>
    public static IReadOnlyList<string> SecretsFor(string digits, params IEnumerable<string> ciphertexts)
        => [
            digits,
            $"{digits[..3]}-{digits[3..5]}-{digits[5..]}",
            $"{digits[..3]} {digits[3..5]} {digits[5..]}",
            TestBowlerPii.Hash(digits).Value,
            .. ciphertexts.Where(c => !string.IsNullOrEmpty(c))
        ];

    public static void ShouldHoldNone(string? text, IReadOnlyCollection<string> secrets)
    {
        foreach (var secret in secrets)
        {
            (text ?? string.Empty).ShouldNotContain(secret, Case.Sensitive, $"Text leaked a secret: {text}");
        }
    }

    public static void ShouldHoldNone(IEnumerable<FakeLogRecord> records, IReadOnlyCollection<string> secrets)
    {
        foreach (var record in records)
        {
            ShouldHoldNone(record.Message, secrets);
            ShouldHoldNone(record.Exception?.ToString(), secrets);

            foreach (var pair in record.StructuredState ?? [])
            {
                ShouldHoldNone(pair.Value, secrets);
            }

            foreach (var scope in record.Scopes)
            {
                ShouldHoldNone(scope?.ToString(), secrets);
            }
        }
    }

    public static void ShouldHoldNone(DiscordAlert? alert, IReadOnlyCollection<string> secrets)
        => ShouldHoldNone(
            alert is null ? null : alert.Title + " " + alert.Body + " " + string.Join(" ", alert.Metadata?.Values ?? []),
            secrets);
}
