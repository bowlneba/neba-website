namespace Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

/// <summary>One oil pattern, with the tournaments using it.</summary>
public sealed record OilPatternRecordResponse
{
    /// <summary>ID.</summary><example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string OilPatternId { get; init; }

    /// <summary>Name.</summary><example>Dead Man's Curve V2</example>
    public required string Name { get; init; }

    /// <summary>Length in feet.</summary><example>40</example>
    public required int Length { get; init; }

    /// <summary>Oil volume in mL.</summary><example>25.5</example>
    public required decimal Volume { get; init; }

    /// <summary>Left ratio.</summary><example>3.5</example>
    public required decimal LeftRatio { get; init; }

    /// <summary>Right ratio.</summary><example>3.5</example>
    public required decimal RightRatio { get; init; }

    /// <summary>Kegel library ID.</summary><example>fec2cae3-d052-ec11-8c62-000d3a5afd36</example>
    public Guid? KegelId { get; init; }

    /// <summary>Length category.</summary><example>Medium</example>
    public required string LengthCategory { get; init; }

    /// <summary>Ratio category.</summary><example>Sport</example>
    public required string RatioCategory { get; init; }

    /// <summary>Row version to send back on update.</summary><example>731</example>
    public required uint Version { get; init; }

    /// <summary>Tournaments using the pattern, newest first.</summary>
    public required IReadOnlyCollection<OilPatternTournamentResponse> Tournaments { get; init; }
}
