using System.Diagnostics.CodeAnalysis;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// The stored form of an SSN: exactly nine ASCII digits, no dashes.
/// </summary>
internal static class SsnFormat
{
    public const int Length = 9;

    /// <summary>
    /// Drops dashes and spaces, then accepts exactly nine ASCII digits. Callers report a failure by bowler, never
    /// with the input.
    /// </summary>
    public static bool TryNormalize(string? raw, [NotNullWhen(true)] out string? digits)
    {
        digits = null;

        if (string.IsNullOrEmpty(raw))
        {
            return false;
        }

        Span<char> buffer = stackalloc char[Length];
        var count = 0;

        try
        {
            foreach (var c in raw)
            {
                if (c is '-' or ' ')
                {
                    continue;
                }

                if (!char.IsAsciiDigit(c) || count == Length)
                {
                    return false;
                }

                buffer[count++] = c;
            }

            if (count != Length)
            {
                return false;
            }

            digits = new string(buffer);

            return true;
        }
        finally
        {
            buffer.Clear();
        }
    }
}
