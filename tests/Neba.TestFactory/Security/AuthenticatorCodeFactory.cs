using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;

namespace Neba.TestFactory.Security;

/// <summary>
/// Plays the authenticator app: the six-digit code for a shared key (RFC 6238, SHA-1, 30 second steps).
/// Identity reads the system clock, so make a code just before using it.
/// </summary>
public static class AuthenticatorCodeFactory
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int StepSeconds = 30;

    // Wider than the steps Identity accepts, so a "wrong" code stays wrong while the clock moves.
    private const int AvoidedSteps = 4;

    public static string Create(string sharedKey, DateTimeOffset? at = null)
        => Compute(Decode(sharedKey), StepOf(at ?? DateTimeOffset.UtcNow));

    /// <summary>A well-formed code that the key does not accept now.</summary>
    public static string CreateWrong(string sharedKey)
    {
        var key = Decode(sharedKey);
        var step = StepOf(DateTimeOffset.UtcNow);
        var valid = Enumerable.Range(-AvoidedSteps, (AvoidedSteps * 2) + 1)
            .Select(offset => Compute(key, step + offset))
            .ToHashSet(StringComparer.Ordinal);

        return Enumerable.Range(0, valid.Count + 1)
            .Select(number => number.ToString("D6", CultureInfo.InvariantCulture))
            .First(code => !valid.Contains(code));
    }

    private static long StepOf(DateTimeOffset at) => at.ToUnixTimeSeconds() / StepSeconds;

    private static string Compute(byte[] key, long step)
    {
        Span<byte> counter = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);

#pragma warning disable CA5350 // RFC 6238 and authenticator apps use HMAC-SHA1.
        var hash = HMACSHA1.HashData(key, counter);
#pragma warning restore CA5350

        var offset = hash[^1] & 0x0F;
        var number = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset, sizeof(int))) & 0x7FFFFFFF;

        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    private static byte[] Decode(string sharedKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sharedKey);

        var bytes = new List<byte>();
        var buffer = 0;
        var bits = 0;

        foreach (var character in sharedKey.Where(c => c is not (' ' or '=')))
        {
            var value = Base32Alphabet.IndexOf(char.ToUpperInvariant(character), StringComparison.Ordinal);

            if (value < 0)
            {
                throw new FormatException("The shared key is not Base32.");
            }

            buffer = ((buffer << 5) | value) & 0xFFFF;
            bits += 5;

            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)(buffer >> bits));
            }
        }

        return [.. bytes];
    }
}