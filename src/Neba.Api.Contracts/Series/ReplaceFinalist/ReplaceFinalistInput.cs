namespace Neba.Api.Contracts.Series.ReplaceFinalist;

/// <summary>The finalist to replace and the bowler who takes the place.</summary>
public sealed record ReplaceFinalistInput
{
    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }

    /// <summary>The finalist who leaves the Finale.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIK</example>
    public required string OutgoingBowlerId { get; init; }

    /// <summary>The bowler below the cut who joins it.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIL</example>
    public required string IncomingBowlerId { get; init; }
}
