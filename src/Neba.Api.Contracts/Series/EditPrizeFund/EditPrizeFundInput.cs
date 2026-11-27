namespace Neba.Api.Contracts.Series.EditPrizeFund;

/// <summary>The whole prize fund. A position left out is not set.</summary>
public sealed record EditPrizeFundInput
{
    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }

    /// <summary>One row per set position.</summary>
    public required IReadOnlyList<SeriesPrizeInput> Amounts { get; init; }
}
