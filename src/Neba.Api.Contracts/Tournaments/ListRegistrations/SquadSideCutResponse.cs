namespace Neba.Api.Contracts.Tournaments.ListRegistrations;

/// <summary>A side cut of the squad's tournament.</summary>
public sealed record SquadSideCutResponse
{
    /// <summary>The side cut's ID.</summary>
    /// <example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string SideCutId { get; init; }

    /// <summary>The side cut's name.</summary>
    /// <example>Senior</example>
    public required string Name { get; init; }

    /// <summary>The side cut's color, as HTML.</summary>
    /// <example>#0000FF</example>
    public required string Color { get; init; }

    /// <summary>Side cuts with the same number are combined.</summary>
    /// <example>1</example>
    public required int Priority { get; init; }

    /// <summary>One spot for this many entries.</summary>
    /// <example>7</example>
    public required int Ratio { get; init; }

    /// <summary>Where the side cut comes in a list.</summary>
    /// <example>3</example>
    public required int DisplayOrder { get; init; }
}
