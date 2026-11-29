namespace Neba.Api.Contracts.Series.GetSeriesAdvancement;

/// <summary>The Finale's state.</summary>
public sealed record AdvancementFinaleResponse
{
    /// <summary>The configured finalist count.</summary>
    /// <example>4</example>
    public required int FinalistCount { get; init; }

    /// <summary>When the Finale became Official.</summary>
    /// <example>2026-03-14T18:00:00Z</example>
    public DateTimeOffset? OfficialAt { get; init; }

    /// <summary>A finalist can be replaced.</summary>
    /// <example>true</example>
    public required bool CanReplace { get; init; }

    /// <summary>The finishing order can be entered or changed.</summary>
    /// <example>true</example>
    public required bool CanEnterOrder { get; init; }

    /// <summary>The Finale can be marked Official, subject to amounts being set.</summary>
    /// <example>false</example>
    public required bool CanMarkOfficial { get; init; }
}