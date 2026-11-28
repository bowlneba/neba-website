namespace Neba.Api.Contracts.Series.MakeFinaleOfficial;

/// <summary>Make Finale official request.</summary>
public sealed record MakeFinaleOfficialRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string Id { get; init; }

    /// <summary>The confirmation that carries the Version.</summary>
    public required MakeFinaleOfficialInput Official { get; init; }
}
