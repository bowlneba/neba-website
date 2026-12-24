namespace Neba.Api.Contracts.Fines.GetFineCounts;

/// <summary>Counts of bowler fines.</summary>
public sealed record FineCountsResponse
{
    /// <summary>How many fines are unpaid, from any year.</summary>
    /// <example>3</example>
    public required int Unpaid { get; init; }
}
