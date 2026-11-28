namespace Neba.Api.Contracts.Series.MakeFinaleOfficial;

/// <summary>Make Finale official input.</summary>
public sealed record MakeFinaleOfficialInput
{
    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }

    /// <summary>Amounts that differ from the prize fund. Needs Series.ManagePayouts. Leave out to pay the prize fund.</summary>
    public IReadOnlyList<SeriesPayoutAmountInput>? Amounts { get; init; }
}
