namespace Neba.Api.Contracts.Series.ReplaceFinalist;

/// <summary>Replace finalist request.</summary>
public sealed record ReplaceFinalistRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string Id { get; init; }

    /// <summary>The two bowlers to swap.</summary>
    public required ReplaceFinalistInput Replacement { get; init; }
}
