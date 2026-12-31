namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>A saved printed copy.</summary>
public sealed record SavedPrizeListCopyResponse
{
    /// <summary>The tournament file that holds it.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string ArtifactId { get; init; }

    /// <summary>When it was made.</summary>
    /// <example>2026-11-15T18:30:00+00:00</example>
    public required DateTimeOffset MadeAtUtc { get; init; }

    /// <summary>Whether the list has changed since.</summary>
    /// <example>false</example>
    public required bool IsOutOfDate { get; init; }
}
