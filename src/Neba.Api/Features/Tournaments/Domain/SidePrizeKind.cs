using Ardalis.SmartEnum;

using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What a side prize is for.</summary>
public sealed class SidePrizeKind : SmartEnum<SidePrizeKind>
{
    /// <summary>High qualifier.</summary>
    public static readonly SidePrizeKind HighQualifier = new(SidePrizeKindNames.HighQualifier, SidePrizeKindValues.HighQualifier);

    /// <summary>High side cut.</summary>
    public static readonly SidePrizeKind HighSideCut = new(SidePrizeKindNames.HighSideCut, SidePrizeKindValues.HighSideCut);

    /// <summary>Bowling ball.</summary>
    public static readonly SidePrizeKind Ball = new(SidePrizeKindNames.Ball, SidePrizeKindValues.Ball);

    /// <summary>Cash in place of a Champions entry.</summary>
    public static readonly SidePrizeKind TitleEntryCash = new(SidePrizeKindNames.TitleEntryCash, SidePrizeKindValues.TitleEntryCash);

    /// <summary>Unused Champions entry.</summary>
    public static readonly SidePrizeKind UnusedEntry = new(SidePrizeKindNames.UnusedEntry, SidePrizeKindValues.UnusedEntry);

    private SidePrizeKind(string name, int value) : base(name, value) { }
}
