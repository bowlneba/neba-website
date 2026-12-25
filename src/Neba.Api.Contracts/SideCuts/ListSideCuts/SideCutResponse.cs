namespace Neba.Api.Contracts.SideCuts.ListSideCuts;

/// <summary>A side cut a tournament can have.</summary>
public sealed record SideCutResponse
{
    /// <summary>The side cut's ID.</summary>
    /// <example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string Id { get; init; }

    /// <summary>The side cut's name.</summary>
    /// <example>Senior</example>
    public required string Name { get; init; }

    /// <summary>The side cut's color, as HTML.</summary>
    /// <example>#0000FF</example>
    public required string Color { get; init; }

    /// <summary>Where the side cut comes in a list.</summary>
    /// <example>3</example>
    public required int DisplayOrder { get; init; }
}
