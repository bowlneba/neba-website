namespace Neba.Api.Contracts.Series.MakeStageOfficial;

/// <summary>Make stage official request.</summary>
public sealed record MakeStageOfficialRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1K</example>
    public required string Id { get; init; }

    /// <summary>The Series tournament id.</summary>
    /// <example>01JSTX1234567890ABCDEFGH11</example>
    public required string StageId { get; init; }

    /// <summary>The confirmation that carries the Version.</summary>
    public required MakeStageOfficialInput Official { get; init; }
}