namespace Neba.Api.Contracts.SideCuts.ListSideCuts;

/// <summary>The side cuts a tournament can have, and the kinds of bowler they tell apart.</summary>
public sealed record ListSideCutsResponse
{
    /// <summary>The active side cuts, in display order.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<SideCutResponse> SideCuts { get; init; }

    /// <summary>One row for each kind of bowler, women first.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<SideCutProfileResponse> Profiles { get; init; }
}
