namespace Neba.Api.Contracts.Series.MakePointsListOfficial;

/// <summary>Make point list official request.</summary>
public sealed record MakePointsListOfficialRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string Id { get; init; }

    /// <summary>The confirmation that carries the Version.</summary>
    public required PointsListVersionInput Official { get; init; }
}