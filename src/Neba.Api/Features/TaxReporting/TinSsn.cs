using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// An SSN's ciphertext and hash, read from one row. Prints neither.
/// </summary>
internal sealed record TinSsn(Encrypted<BowlerPii> Encrypted, Hashed<BowlerPii> Hash)
{
    public override string ToString() => "[REDACTED]";
}
