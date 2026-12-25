namespace Neba.Api.Contracts.SideCuts.ListSideCuts;

/// <summary>A kind of bowler the side cuts tell apart.</summary>
public sealed record SideCutProfileResponse
{
    /// <summary>"Female", "Male", or null for everyone.</summary>
    /// <example>Female</example>
    public required string? Gender { get; init; }

    /// <summary>The youngest age of this kind, or null for no lower limit.</summary>
    /// <example>50</example>
    public required int? MinimumAge { get; init; }

    /// <summary>The oldest age of this kind, or null for no upper limit.</summary>
    /// <example>59</example>
    public required int? MaximumAge { get; init; }

    /// <summary>The side cuts this kind fits, in display order.</summary>
    /// <example>["01J7ZK8X6ZQJ8V3F8N9T9C9R2E"]</example>
    public required IReadOnlyCollection<string> SideCutIds { get; init; }
}
