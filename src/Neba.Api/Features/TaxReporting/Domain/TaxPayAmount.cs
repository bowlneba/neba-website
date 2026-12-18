using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>What NEBA paid one person for work in one tax year.</summary>
internal sealed class TaxPayAmount
{
    public const decimal MaxAmount = TaxPayLimits.MaxAmount;

    private TaxPayAmount()
    {
    }

    public TaxPayAmountId Id { get; private init; }

    public BowlerId BowlerId { get; private init; }

    public int TaxYear { get; private init; }

    [PrivateData]
    public decimal Amount { get; private set; }

    /// <summary>The year's entry count when the amount was last saved.</summary>
    public int EntryCountWhenSet { get; private set; }

    public string EnteredBy { get; private set; } = null!;

    [PrivateData]
    public string EnteredByName { get; private set; } = null!;

    public DateTimeOffset EnteredAtUtc { get; private set; }

    /// <summary>The row version (xmin). Set by the database.</summary>
    [SuppressMessage("Major Code Smell", "S1144", Justification = "EF writes the row version through the setter.")]
    [SuppressMessage("Roslynator", "RCS1170", Justification = "EF writes the row version through the setter.")]
    public uint Version { get; private set; }

    /// <summary>A deceased bowler cannot be added. Changing a row that already exists is history and stays allowed.</summary>
    public static ErrorOr<TaxPayAmount> Create(
        BowlerId bowlerId, int taxYear, decimal amount, FilingActor actor, int entryCount, DateTimeOffset now,
        bool isDeceased)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentOutOfRangeException.ThrowIfNegative(entryCount);

        if (isDeceased)
        {
            return TaxPayErrors.BowlerNotSelectable(bowlerId);
        }

        if (taxYear is < Domain.TaxYear.MinYear or > Domain.TaxYear.MaxYear)
        {
            return TaxPayErrors.YearInvalid;
        }

        return IsValid(amount)
            ? new TaxPayAmount
            {
                Id = TaxPayAmountId.New(),
                BowlerId = bowlerId,
                TaxYear = taxYear,
                Amount = amount,
                EntryCountWhenSet = entryCount,
                EnteredBy = actor.Id,
                EnteredByName = actor.Name,
                EnteredAtUtc = now,
            }
            : TaxPayErrors.AmountInvalid;
    }

    /// <summary>True when the value changed. Saving the same value still refreshes the count and stamps.</summary>
    public ErrorOr<bool> ChangeAmount(decimal amount, FilingActor actor, int entryCount, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentOutOfRangeException.ThrowIfNegative(entryCount);

        if (!IsValid(amount))
        {
            return TaxPayErrors.AmountInvalid;
        }

        var changed = amount != Amount;

        Amount = amount;
        EntryCountWhenSet = entryCount;
        EnteredBy = actor.Id;
        EnteredByName = actor.Name;
        EnteredAtUtc = now;

        return changed;
    }

    public bool IsMarkedFor(int currentTotal)
        => TaxPayCountRules.IsMarked(EntryCountWhenSet, currentTotal);

    /// <summary>The audit row for the state now held; <paramref name="oldAmount"/> is null for an add.</summary>
    public TaxPayAmountChange RecordChange(decimal? oldAmount)
        => TaxPayAmountChange.Create(
            BowlerId, TaxYear, oldAmount, Amount, EntryCountWhenSet, new FilingActor(EnteredBy, EnteredByName, null),
            EnteredAtUtc);

    /// <summary>The audit row for removing this amount. The caller deletes the row.</summary>
    public TaxPayAmountChange Remove(FilingActor actor, int entryCount, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentOutOfRangeException.ThrowIfNegative(entryCount);

        return TaxPayAmountChange.Create(BowlerId, TaxYear, Amount, null, entryCount, actor, now);
    }

    public override string ToString()
        => Id.ToString();

    /// <summary>Above zero, in whole cents, and at most <see cref="MaxAmount"/>.</summary>
    public static bool IsValid(decimal amount)
        => amount > 0 && amount <= MaxAmount && decimal.Round(amount, 2) == amount;
}