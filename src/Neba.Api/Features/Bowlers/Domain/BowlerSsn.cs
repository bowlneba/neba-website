using Neba.Api.Encryption;

namespace Neba.Api.Features.Bowlers.Domain;

/// <summary>
/// A bowler's SSN, encrypted with <see cref="BowlerPii"/>. Kept apart from <see cref="Bowler"/> with no navigation,
/// so loading it is a deliberate act. Read and written only through <see cref="BowlerSsnStore"/>.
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
