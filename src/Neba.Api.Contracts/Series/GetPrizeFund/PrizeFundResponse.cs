namespace Neba.Api.Contracts.Series.GetPrizeFund;

/// <summary>A Series' prize fund and saved payouts.</summary>
public sealed record PrizeFundResponse
{
    /// <summary>Concurrency token for writes.</summary>
    /// <example>3</example>
    public required int Version { get; init; }

    /// <summary>Rows to offer: the positions once computed, else the last Survivor advancing count, else 0.</summary>
    /// <example>20</example>
    public required int ExpectedPositionCount { get; init; }

    /// <summary>The finalist count, or null with no Finale.</summary>
    /// <example>4</example>
    public int? FinalistCount { get; init; }

    /// <summary>Positions with an amount or a payout, in order.</summary>
    public required IReadOnlyList<PrizeFundRowResponse> Positions { get; init; }
}
