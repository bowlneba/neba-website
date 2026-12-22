namespace Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

/// <summary>Updates an oil pattern.</summary>
public sealed record UpdateOilPatternRequest
{
    /// <summary>The pattern's ID, from the route.</summary>
    /// <example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string OilPatternId { get; init; }

    /// <summary>The version read with the pattern.</summary>
    /// <example>731</example>
    public required uint Version { get; init; }

    /// <summary>The new details.</summary>
    public required OilPatternInput OilPattern { get; init; }
}
