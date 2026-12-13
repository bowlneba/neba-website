using System.Text;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Hashes the legal name with the SSN's hash, so a change to either is seen without decrypting. Case, outer spaces
/// and how an accent is composed do not count, and nor does the nickname.
/// </summary>
internal static class TinPairHash
{
    private const char Separator = '\u001f';

    public static TinFingerprint Compute(IHasher<BowlerPii> hasher, Name name, Hashed<BowlerPii> ssnHash)
    {
        var pair = string.Join(
            Separator,
            "tin-pair:v1",
            Part(name.FirstName),
            Part(name.MiddleName),
            Part(name.LastName),
            Part(name.Suffix?.Value),
            ssnHash.Value);

        return new TinFingerprint(hasher.Hash(pair).Value, ssnHash.Value);
    }

    private static string Part(string? value)
        => (value ?? string.Empty).Trim().Normalize(NormalizationForm.FormC).ToUpperInvariant();
}
