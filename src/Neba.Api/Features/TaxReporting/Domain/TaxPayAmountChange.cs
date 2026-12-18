using Neba.Api.Contracts.Compliance;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>One add, change or removal of a pay amount. Append-only.</summary>
internal sealed class TaxPayAmountChange
{
    private TaxPayAmountChange()
    {
    }

    public BowlerId BowlerId { get; private init; }

    public int TaxYear { get; private init; }

    [PrivateData]
    public decimal? OldAmount { get; private init; }

    [PrivateData]
    public decimal? NewAmount { get; private init; }

    public int EntryCount { get; private init; }

    public string ChangedBy { get; private init; } = null!;

    [PrivateData]
    public string ChangedByName { get; private init; } = null!;

    public DateTimeOffset ChangedAtUtc { get; private init; }

    internal static TaxPayAmountChange Create(
        BowlerId bowlerId, int taxYear, decimal? oldAmount, decimal? newAmount, int entryCount,
        string changedBy, string changedByName, DateTimeOffset changedAtUtc)
        => new()
        {
            BowlerId = bowlerId,
            TaxYear = taxYear,
            OldAmount = oldAmount,
            NewAmount = newAmount,
            EntryCount = entryCount,
            ChangedBy = changedBy,
            ChangedByName = changedByName,
            ChangedAtUtc = changedAtUtc,
        };

    public override string ToString()
        => BowlerId.ToString();
}
