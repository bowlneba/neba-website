using Neba.Api.Encryption;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// A bowler's SSN, encrypted with <see cref="BowlerPii"/>. Kept apart from <see cref="Bowler"/> with no navigation,
/// so loading it is a deliberate act. Written only through <see cref="BowlerSsnStore"/>. Two other readers are allowed:
/// <c>Neba.Api.Features.TaxReporting.SsnOnFile</c> reads which bowlers have a row (ids only), and
/// <c>Neba.Api.Features.TaxReporting.TinSsnReader</c> reads the hash and ciphertext for a TIN check or a return.
/// </summary>
internal sealed class BowlerSsn
{
    // For EF Core.
    private BowlerSsn()
    {
    }

    private BowlerSsn(BowlerId bowlerId, EncryptedValue<BowlerPii> ssn)
    {
        BowlerId = bowlerId;
        Ssn = ssn;
    }

    public BowlerId BowlerId { get; }

    public EncryptedValue<BowlerPii> Ssn { get; private set; } = null!;

    internal static BowlerSsn Create(BowlerId bowlerId, EncryptedValue<BowlerPii> ssn)
    {
        ArgumentNullException.ThrowIfNull(ssn);

        return new BowlerSsn(bowlerId, ssn);
    }

    internal void Replace(EncryptedValue<BowlerPii> ssn)
    {
        ArgumentNullException.ThrowIfNull(ssn);

        Ssn = ssn;
    }
}