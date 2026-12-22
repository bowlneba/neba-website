namespace Neba.Api.Contracts.OilPatterns;

/// <summary>
/// The details of an oil pattern, as sent to create or update one.
/// </summary>
public sealed record OilPatternInput
{
    /// <summary>The pattern's name.</summary>
    /// <example>Dead Man's Curve V2</example>
    public required string Name { get; init; }

    /// <summary>The pattern's length, in feet. At most 60.</summary>
    /// <example>40</example>
    public required int Length { get; init; }

    /// <summary>The total oil volume applied, in milliliters. Below 100.</summary>
    /// <example>25.5</example>
    public required decimal Volume { get; init; }

    /// <summary>The left-side ratio. Below 100.</summary>
    /// <example>3.5</example>
    public required decimal LeftRatio { get; init; }

    /// <summary>The right-side ratio. Below 100.</summary>
    /// <example>3.5</example>
    public required decimal RightRatio { get; init; }

    /// <summary>
    /// The Kegel pattern catalog identifier, if this pattern corresponds to one. Must be unique when provided.
    /// </summary>
    /// <example>fec2cae3-d052-ec11-8c62-000d3a5afd36</example>
    public Guid? KegelId { get; init; }
}
